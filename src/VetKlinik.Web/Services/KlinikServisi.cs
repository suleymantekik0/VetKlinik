using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>Listeleme ekranında gösterilen klinik özeti.</summary>
public record KlinikListeOgesi(int Id, string Ad, string Telefon, string Adres, bool Aktif, int HizmetSayisi, int VeterinerSayisi);

/// <summary>Bir günün çalışma saati (kaydetme için).</summary>
public record CalismaSaatiGirdisi(DayOfWeek Gun, bool Kapali, TimeOnly? Acilis, TimeOnly? Kapanis);

public interface IKlinikServisi
{
    Task<List<KlinikListeOgesi>> ListeleAsync();
    Task<Klinik?> GetirAsync(int id, bool calismaSaatleriyle = false);
    Task<IslemSonucu<int>> EkleAsync(Klinik klinik);
    Task<IslemSonucu> GuncelleAsync(Klinik klinik);
    Task<IslemSonucu> SilAsync(int id);
    Task<IslemSonucu> CalismaSaatleriniKaydetAsync(int klinikId, IReadOnlyList<CalismaSaatiGirdisi> saatler);
}

public class KlinikServisi(ApplicationDbContext db) : IKlinikServisi
{
    public Task<List<KlinikListeOgesi>> ListeleAsync() =>
        db.Klinikler
            .AsNoTracking()
            .OrderByDescending(k => k.Aktif).ThenBy(k => k.Ad)
            .Select(k => new KlinikListeOgesi(
                k.Id, k.Ad, k.Telefon, k.Adres, k.Aktif,
                k.Hizmetler.Count, k.Veterinerler.Count))
            .ToListAsync();

    public Task<Klinik?> GetirAsync(int id, bool calismaSaatleriyle = false)
    {
        IQueryable<Klinik> sorgu = db.Klinikler.AsNoTracking();
        if (calismaSaatleriyle)
            sorgu = sorgu.Include(k => k.CalismaSaatleri);
        return sorgu.FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task<IslemSonucu<int>> EkleAsync(Klinik klinik)
    {
        if (await AdKullaniliyorMuAsync(klinik.Ad, haricId: null))
            return IslemSonucu<int>.Basarisiz($"\"{klinik.Ad}\" adında bir klinik zaten var.");

        // Yeni kliniğe varsayılan haftalık program: hafta içi 09:00-18:00, hafta sonu kapalı.
        // Admin daha sonra "Çalışma Saatleri" ekranından değiştirebilir.
        klinik.CalismaSaatleri.Clear();
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            var haftaSonu = gun is DayOfWeek.Saturday or DayOfWeek.Sunday;
            klinik.CalismaSaatleri.Add(new KlinikCalismaSaati
            {
                Gun = gun,
                Kapali = haftaSonu,
                AcilisSaati = haftaSonu ? default : new TimeOnly(9, 0),
                KapanisSaati = haftaSonu ? default : new TimeOnly(18, 0)
            });
        }

        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();
        return IslemSonucu<int>.Tamam(klinik.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Klinik klinik)
    {
        var mevcut = await db.Klinikler.FindAsync(klinik.Id);
        if (mevcut is null)
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");
        if (await AdKullaniliyorMuAsync(klinik.Ad, haricId: klinik.Id))
            return IslemSonucu.Basarisiz($"\"{klinik.Ad}\" adında başka bir klinik var.");

        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        mevcut.Email = klinik.Email;
        mevcut.Aktif = klinik.Aktif;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik is null)
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");

        // Hizmet ve hekim kayıtları kliniğe bağlı (Restrict). Geçmiş randevular kaybolmasın diye
        // önce onların taşınması/silinmesi gerekir; bunun yerine klinik pasif yapılabilir.
        var hizmetSayisi = await db.Hizmetler.CountAsync(h => h.KlinikId == id);
        var hekimSayisi = await db.Veterinerler.CountAsync(v => v.KlinikId == id);
        if (hizmetSayisi > 0 || hekimSayisi > 0)
            return IslemSonucu.Basarisiz(
                $"Bu klinikte {hizmetSayisi} hizmet ve {hekimSayisi} hekim kayıtlı olduğu için silinemez. " +
                "Kliniği kullanımdan kaldırmak için düzenleme ekranından pasif yapabilirsiniz.");

        db.Klinikler.Remove(klinik); // çalışma saatleri cascade ile silinir
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> CalismaSaatleriniKaydetAsync(int klinikId, IReadOnlyList<CalismaSaatiGirdisi> saatler)
    {
        var klinik = await db.Klinikler
            .Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync(k => k.Id == klinikId);
        if (klinik is null)
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");

        if (saatler.Select(s => s.Gun).Distinct().Count() != saatler.Count)
            return IslemSonucu.Basarisiz("Aynı gün birden fazla kez gönderildi.");

        foreach (var s in saatler.Where(s => !s.Kapali))
        {
            if (s.Acilis is null || s.Kapanis is null)
                return IslemSonucu.Basarisiz($"{GunAdi(s.Gun)} için açılış ve kapanış saati girilmelidir.");
            if (s.Acilis >= s.Kapanis)
                return IslemSonucu.Basarisiz($"{GunAdi(s.Gun)} için kapanış saati açılıştan sonra olmalıdır.");
        }

        foreach (var s in saatler)
        {
            var kayit = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == s.Gun);
            if (kayit is null)
            {
                kayit = new KlinikCalismaSaati { Gun = s.Gun };
                klinik.CalismaSaatleri.Add(kayit);
            }
            kayit.Kapali = s.Kapali;
            kayit.AcilisSaati = s.Kapali ? default : s.Acilis!.Value;
            kayit.KapanisSaati = s.Kapali ? default : s.Kapanis!.Value;
        }

        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private Task<bool> AdKullaniliyorMuAsync(string ad, int? haricId)
    {
        var aranan = ad.Trim().ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
        return db.Klinikler.AnyAsync(k => k.Ad.ToLower() == aranan && k.Id != haricId);
    }

    private static string GunAdi(DayOfWeek gun) =>
        System.Globalization.CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}
