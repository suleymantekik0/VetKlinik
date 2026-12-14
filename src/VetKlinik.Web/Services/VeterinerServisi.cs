using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>Hekim listesinde gösterilen özet.</summary>
public record VeterinerListeOgesi(
    int Id, string TamAd, string KlinikAd, string? Email, string? Telefon, bool Aktif,
    List<string> Uzmanliklar, int HizmetSayisi, int MusaitGunSayisi);

/// <summary>Hekim listesi filtreleri. Boş bırakılan alan filtrelenmez.</summary>
public record VeterinerFiltresi(int? KlinikId = null, int? UzmanlikId = null, string? Arama = null, bool? Aktif = null);

/// <summary>Hekim ekleme/güncelleme verisi (formdan bağımsız; API ve MCP de kullanabilir).</summary>
public record VeterinerGirdisi(
    int Id, int KlinikId, string Ad, string Soyad, string Unvan, string? Telefon, string? Biyografi, bool Aktif,
    IReadOnlyCollection<int> UzmanlikIdleri, IReadOnlyCollection<int> HizmetIdleri);

/// <summary>Hekimin bir gündeki müsait olduğu zaman aralığı.</summary>
public record MusaitlikGirdisi(DayOfWeek Gun, TimeOnly Baslangic, TimeOnly Bitis);

public interface IVeterinerServisi
{
    Task<List<VeterinerListeOgesi>> ListeleAsync(VeterinerFiltresi filtre);
    /// <summary>Klinik, hesap, uzmanlık, hizmet ve müsaitlikleriyle birlikte getirir.</summary>
    Task<Veteriner?> GetirAsync(int id);
    Task<IslemSonucu<int>> EkleAsync(VeterinerGirdisi girdi, string email, string sifre);
    Task<IslemSonucu> GuncelleAsync(VeterinerGirdisi girdi);
    Task<IslemSonucu> SilAsync(int id);
    Task<IslemSonucu> MusaitlikleriKaydetAsync(int veterinerId, IReadOnlyList<MusaitlikGirdisi> araliklar);
    /// <summary>Giriş yapan Veteriner rolündeki kullanıcının hekim kaydı (hesap bağlı değilse null).</summary>
    Task<Veteriner?> KullaniciyaGoreGetirAsync(string kullaniciId);
}

public class VeterinerServisi(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IVeterinerServisi
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<List<VeterinerListeOgesi>> ListeleAsync(VeterinerFiltresi filtre)
    {
        var sorgu = db.Veterinerler.AsNoTracking().AsQueryable();

        if (filtre.KlinikId is int klinikId)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId);
        if (filtre.UzmanlikId is int uzmanlikId)
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));
        if (filtre.Aktif is bool aktif)
            sorgu = sorgu.Where(v => v.Aktif == aktif);
        if (!string.IsNullOrWhiteSpace(filtre.Arama))
        {
            var aranan = filtre.Arama.Trim().ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
            sorgu = sorgu.Where(v => (v.Ad + " " + v.Soyad).ToLower().Contains(aranan));
        }

        return await sorgu
            .OrderByDescending(v => v.Aktif).ThenBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new VeterinerListeOgesi(
                v.Id, v.Unvan + " " + v.Ad + " " + v.Soyad, v.Klinik!.Ad,
                v.Kullanici != null ? v.Kullanici.Email : null, v.Telefon, v.Aktif,
                v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.Hizmetler.Count,
                v.Musaitlikler.Select(m => m.Gun).Distinct().Count()))
            .ToListAsync();
    }

    public Task<Veteriner?> KullaniciyaGoreGetirAsync(string kullaniciId) =>
        db.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

    public Task<Veteriner?> GetirAsync(int id) =>
        db.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<IslemSonucu<int>> EkleAsync(VeterinerGirdisi girdi, string email, string sifre)
    {
        var kontrol = await KontrolEtAsync(girdi);
        if (!kontrol.Basarili)
            return IslemSonucu<int>.Basarisiz(kontrol.Hata!);

        // Hesap ve hekim kaydı birlikte oluşur: biri başarısız olursa ikisi de geri alınır.
        // UserManager aynı DbContext'i kullandığı için tek transaction yeterli.
        await using var tx = await db.Database.BeginTransactionAsync();

        var kullanici = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            EmailConfirmed = true,
            Ad = girdi.Ad.Trim(),
            Soyad = girdi.Soyad.Trim(),
            PhoneNumber = girdi.Telefon
        };
        var hesap = await userManager.CreateAsync(kullanici, sifre);
        if (!hesap.Succeeded)
            return IslemSonucu<int>.Basarisiz(string.Join(" ", hesap.Errors.Select(e => e.Description).Distinct()));

        var rol = await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        if (!rol.Succeeded)
            return IslemSonucu<int>.Basarisiz(string.Join(" ", rol.Errors.Select(e => e.Description)));

        var veteriner = new Veteriner { KullaniciId = kullanici.Id };
        await AlanlariAktarAsync(veteriner, girdi);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        await tx.CommitAsync();
        return IslemSonucu<int>.Tamam(veteriner.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(VeterinerGirdisi girdi)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == girdi.Id);
        if (veteriner is null)
            return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        var kontrol = await KontrolEtAsync(girdi);
        if (!kontrol.Basarili)
            return kontrol;

        if (veteriner.KlinikId != girdi.KlinikId && await db.Randevular.AnyAsync(r => r.VeterinerId == girdi.Id))
            return IslemSonucu.Basarisiz("Randevusu bulunan bir hekim başka bir kliniğe taşınamaz.");

        await AlanlariAktarAsync(veteriner, girdi);

        // Menüde görünen ad hesaptan okunur; ikisi aynı kalsın
        if (veteriner.Kullanici is not null)
        {
            veteriner.Kullanici.Ad = veteriner.Ad;
            veteriner.Kullanici.Soyad = veteriner.Soyad;
            veteriner.Kullanici.PhoneNumber = veteriner.Telefon;
        }

        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var veteriner = await db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        // Randevular hekime bağlı (Restrict): geçmiş muayene kayıtları kaybolmasın
        var randevuSayisi = await db.Randevular.CountAsync(r => r.VeterinerId == id);
        if (randevuSayisi > 0)
            return IslemSonucu.Basarisiz(
                $"Bu hekime ait {randevuSayisi} randevu olduğu için silinemez. " +
                "Yeni randevu almasını engellemek için hekimi pasif yapabilirsiniz.");

        await using var tx = await db.Database.BeginTransactionAsync();

        // Müsaitlikler, uzmanlık ve hizmet eşleşmeleri cascade ile silinir; aşı kayıtlarındaki hekim boşaltılır.
        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();

        // Hekimin giriş hesabı da kaldırılır
        if (veteriner.Kullanici is not null)
        {
            var sonuc = await userManager.DeleteAsync(veteriner.Kullanici);
            if (!sonuc.Succeeded)
                return IslemSonucu.Basarisiz("Hekimin giriş hesabı silinemedi: " +
                                             string.Join(" ", sonuc.Errors.Select(e => e.Description)));
        }

        await tx.CommitAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikleriKaydetAsync(int veterinerId, IReadOnlyList<MusaitlikGirdisi> araliklar)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Include(v => v.Klinik).ThenInclude(k => k!.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner is null)
            return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        foreach (var gunGrubu in araliklar.GroupBy(a => a.Gun))
        {
            var gunAdi = Tr.DateTimeFormat.GetDayName(gunGrubu.Key);

            if (gunGrubu.Any(a => a.Baslangic >= a.Bitis))
                return IslemSonucu.Basarisiz($"{gunAdi}: bitiş saati başlangıçtan sonra olmalıdır.");

            // Müsaitlik kliniğin açık olduğu saatlerin dışına taşamaz
            var calisma = veteriner.Klinik!.CalismaSaatleri.FirstOrDefault(c => c.Gun == gunGrubu.Key);
            if (calisma is null || calisma.Kapali)
                return IslemSonucu.Basarisiz($"{gunAdi}: klinik bu gün kapalı.");
            var disarida = gunGrubu.FirstOrDefault(a => a.Baslangic < calisma.AcilisSaati || a.Bitis > calisma.KapanisSaati);
            if (disarida is not null)
                return IslemSonucu.Basarisiz(
                    $"{gunAdi} {disarida.Baslangic:HH\\:mm}–{disarida.Bitis:HH\\:mm}: klinik bu gün " +
                    $"{calisma.AcilisSaati:HH\\:mm}–{calisma.KapanisSaati:HH\\:mm} arası açık.");

            // Aynı gündeki aralıklar çakışmamalı: sıralayınca her aralık bir öncekinin bitişinden sonra başlamalı
            var sirali = gunGrubu.OrderBy(a => a.Baslangic).ToList();
            for (var i = 1; i < sirali.Count; i++)
                if (sirali[i].Baslangic < sirali[i - 1].Bitis)
                    return IslemSonucu.Basarisiz(
                        $"{gunAdi}: {sirali[i - 1].Baslangic:HH\\:mm}–{sirali[i - 1].Bitis:HH\\:mm} ve " +
                        $"{sirali[i].Baslangic:HH\\:mm}–{sirali[i].Bitis:HH\\:mm} aralıkları çakışıyor.");
        }

        // Haftalık program bütün olarak değiştirilir
        veteriner.Musaitlikler.Clear();
        foreach (var a in araliklar.OrderBy(a => ((int)a.Gun + 6) % 7).ThenBy(a => a.Baslangic))
            veteriner.Musaitlikler.Add(new VeterinerMusaitlik { Gun = a.Gun, BaslangicSaati = a.Baslangic, BitisSaati = a.Bitis });

        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Ekleme ve güncellemede ortak iş kuralları.</summary>
    private async Task<IslemSonucu> KontrolEtAsync(VeterinerGirdisi girdi)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == girdi.KlinikId))
            return IslemSonucu.Basarisiz("Seçilen klinik bulunamadı.");

        var uzmanlikSayisi = await db.UzmanlikAlanlari.CountAsync(u => girdi.UzmanlikIdleri.Contains(u.Id));
        if (uzmanlikSayisi != girdi.UzmanlikIdleri.Distinct().Count())
            return IslemSonucu.Basarisiz("Seçilen uzmanlık alanlarından biri bulunamadı.");

        // Hekim yalnızca kendi kliniğinin hizmetlerini verebilir
        var gecerliHizmet = await db.Hizmetler.CountAsync(h => girdi.HizmetIdleri.Contains(h.Id) && h.KlinikId == girdi.KlinikId);
        if (gecerliHizmet != girdi.HizmetIdleri.Distinct().Count())
            return IslemSonucu.Basarisiz("Hekim yalnızca kendi kliniğinin hizmetlerini verebilir.");

        return IslemSonucu.Tamam();
    }

    private async Task AlanlariAktarAsync(Veteriner v, VeterinerGirdisi g)
    {
        v.KlinikId = g.KlinikId;
        v.Ad = g.Ad.Trim();
        v.Soyad = g.Soyad.Trim();
        v.Unvan = string.IsNullOrWhiteSpace(g.Unvan) ? "Vet. Hek." : g.Unvan.Trim();
        v.Telefon = string.IsNullOrWhiteSpace(g.Telefon) ? null : g.Telefon.Trim();
        v.Biyografi = string.IsNullOrWhiteSpace(g.Biyografi) ? null : g.Biyografi.Trim();
        v.Aktif = g.Aktif;

        // Çoka-çok ilişkiler: listeyi seçilenlerle değiştir (EF ara tablodaki satırları ekler/siler)
        v.Uzmanliklar.Clear();
        foreach (var u in await db.UzmanlikAlanlari.Where(u => g.UzmanlikIdleri.Contains(u.Id)).ToListAsync())
            v.Uzmanliklar.Add(u);

        v.Hizmetler.Clear();
        foreach (var h in await db.Hizmetler.Where(h => g.HizmetIdleri.Contains(h.Id)).ToListAsync())
            v.Hizmetler.Add(h);
    }
}
