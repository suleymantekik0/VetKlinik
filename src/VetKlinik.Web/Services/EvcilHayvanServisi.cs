using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

/// <summary>
/// "Evcil hayvanlarım" listesinde gösterilen özet. SiradakiAsi*: her aşının en son dozuna göre
/// en yakın sonraki doz (yoksa null).
/// </summary>
public record EvcilHayvanListeOgesi(
    int Id, string Ad, HayvanTuru Tur, string Irk, DateOnly DogumTarihi, decimal Kilo,
    Cinsiyet Cinsiyet, string? FotografYolu, int AsiSayisi, int RandevuSayisi,
    DateOnly? SiradakiAsiTarihi, string? SiradakiAsiAdi);

/// <summary>
/// Evcil hayvan ve aşı kayıtları. Tüm metotlar sahibin kullanıcı Id'sini alır:
/// bir üye yalnızca kendi hayvanını görebilir ve değiştirebilir (başkasınınki "bulunamadı" döner).
/// </summary>
public interface IEvcilHayvanServisi
{
    Task<List<EvcilHayvanListeOgesi>> ListeleAsync(string sahipId);
    Task<EvcilHayvan?> GetirAsync(int id, string sahipId);
    Task<IslemSonucu<int>> EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf);
    Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, IFormFile? fotograf, bool fotografiKaldir);
    Task<IslemSonucu> SilAsync(int id, string sahipId);

    Task<IslemSonucu<int>> AsiEkleAsync(AsiKaydi asi, string sahipId);
    Task<AsiKaydi?> AsiGetirAsync(int asiId, string sahipId);
    Task<IslemSonucu> AsiGuncelleAsync(AsiKaydi asi, string sahipId);
    Task<IslemSonucu> AsiSilAsync(int asiId, string sahipId);
}

public class EvcilHayvanServisi(ApplicationDbContext db, IFotografDeposu fotografDeposu) : IEvcilHayvanServisi
{
    private const int EnYuksekYas = 40;

    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public async Task<List<EvcilHayvanListeOgesi>> ListeleAsync(string sahipId)
    {
        var hayvanlar = await db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .Select(h => new
            {
                h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Cinsiyet, h.FotografYolu,
                RandevuSayisi = h.Randevular.Count,
                Asilar = h.AsiKayitlari.Select(a => new { a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi }).ToList()
            })
            .ToListAsync();

        return hayvanlar.Select(h =>
        {
            // Aynı aşı tekrar yapıldıysa eski kaydın "sonraki doz" tarihi artık geçerli değildir
            var siradaki = h.Asilar
                .GroupBy(a => a.AsiAdi.Trim().ToLowerInvariant())
                .Select(g => g.OrderByDescending(a => a.YapilmaTarihi).First())
                .Where(a => a.SonrakiDozTarihi is not null)
                .OrderBy(a => a.SonrakiDozTarihi)
                .FirstOrDefault();

            return new EvcilHayvanListeOgesi(
                h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Cinsiyet, h.FotografYolu,
                h.Asilar.Count, h.RandevuSayisi, siradaki?.SonrakiDozTarihi, siradaki?.AsiAdi);
        }).ToList();
    }

    public Task<EvcilHayvan?> GetirAsync(int id, string sahipId) =>
        db.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.AsiKayitlari).ThenInclude(a => a.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    public async Task<IslemSonucu<int>> EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        var kontrol = await KontrolEtAsync(hayvan);
        if (!kontrol.Basarili)
            return IslemSonucu<int>.Basarisiz(kontrol.Hata!);

        if (fotograf is not null)
        {
            var kayit = await fotografDeposu.KaydetAsync(fotograf);
            if (!kayit.Basarili)
                return IslemSonucu<int>.Basarisiz(kayit.Hata!);
            hayvan.FotografYolu = kayit.Deger;
        }

        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return IslemSonucu<int>.Tamam(hayvan.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, IFormFile? fotograf, bool fotografiKaldir)
    {
        var mevcut = await db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == hayvan.Id && h.SahipId == hayvan.SahipId);
        if (mevcut is null)
            return IslemSonucu.Basarisiz("Evcil hayvan bulunamadı.");

        var kontrol = await KontrolEtAsync(hayvan);
        if (!kontrol.Basarili)
            return kontrol;

        // Doğum tarihi, daha önce girilmiş aşıların tarihinden sonraya alınamaz
        var ilkAsi = await db.AsiKayitlari.Where(a => a.EvcilHayvanId == hayvan.Id)
            .OrderBy(a => a.YapilmaTarihi).Select(a => (DateOnly?)a.YapilmaTarihi).FirstOrDefaultAsync();
        if (ilkAsi is DateOnly ilk && hayvan.DogumTarihi > ilk)
            return IslemSonucu.Basarisiz(
                $"Doğum tarihi, kayıtlı ilk aşının tarihinden ({ilk:dd.MM.yyyy}) sonra olamaz.");

        var eskiFotograf = mevcut.FotografYolu;
        if (fotograf is not null)
        {
            var kayit = await fotografDeposu.KaydetAsync(fotograf);
            if (!kayit.Basarili)
                return IslemSonucu.Basarisiz(kayit.Hata!);
            mevcut.FotografYolu = kayit.Deger;
        }
        else if (fotografiKaldir)
        {
            mevcut.FotografYolu = null;
        }

        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;
        mevcut.Cinsiyet = hayvan.Cinsiyet;
        mevcut.Notlar = hayvan.Notlar;
        await db.SaveChangesAsync();

        // Eski dosya ancak veritabanı güncellendikten sonra silinir
        if (eskiFotograf != mevcut.FotografYolu)
            fotografDeposu.Sil(eskiFotograf);
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, string sahipId)
    {
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);
        if (hayvan is null)
            return IslemSonucu.Basarisiz("Evcil hayvan bulunamadı.");

        var simdi = DateTime.Now;
        var aktifRandevu = await db.Randevular.CountAsync(r =>
            r.EvcilHayvanId == id && r.BaslangicZamani > simdi &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
        if (aktifRandevu > 0)
            return IslemSonucu.Basarisiz(
                $"{hayvan.Ad} için {aktifRandevu} yaklaşan randevu var. Önce bu randevuları iptal edin.");

        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları ve geçmiş randevular da silinir (cascade)
        await db.SaveChangesAsync();
        fotografDeposu.Sil(hayvan.FotografYolu);
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu<int>> AsiEkleAsync(AsiKaydi asi, string sahipId)
    {
        var hayvan = await db.EvcilHayvanlar.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == asi.EvcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
            return IslemSonucu<int>.Basarisiz("Evcil hayvan bulunamadı.");
        if (AsiHatasi(asi, hayvan) is { } hata)
            return IslemSonucu<int>.Basarisiz(hata);

        asi.AsiAdi = asi.AsiAdi.Trim();
        asi.Notlar = string.IsNullOrWhiteSpace(asi.Notlar) ? null : asi.Notlar.Trim();
        asi.VeterinerId = null; // sahibin girdiği kayıt; hekim kaydı muayene ekranından girilir
        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        return IslemSonucu<int>.Tamam(asi.Id);
    }

    public Task<AsiKaydi?> AsiGetirAsync(int asiId, string sahipId) =>
        db.AsiKayitlari.AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvan!.SahipId == sahipId);

    public async Task<IslemSonucu> AsiGuncelleAsync(AsiKaydi girdi, string sahipId)
    {
        var asi = await db.AsiKayitlari.Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == girdi.Id && a.EvcilHayvan!.SahipId == sahipId);
        if (asi is null)
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");
        // Hekimin uyguladığı aşı resmi kayıttır; sahibi değiştiremez
        if (asi.VeterinerId is not null)
            return IslemSonucu.Basarisiz("Hekim tarafından girilen aşı kaydı değiştirilemez.");
        if (AsiHatasi(girdi, asi.EvcilHayvan!) is { } hata)
            return IslemSonucu.Basarisiz(hata);

        asi.AsiAdi = girdi.AsiAdi.Trim();
        asi.YapilmaTarihi = girdi.YapilmaTarihi;
        asi.SonrakiDozTarihi = girdi.SonrakiDozTarihi;
        asi.Notlar = string.IsNullOrWhiteSpace(girdi.Notlar) ? null : girdi.Notlar.Trim();
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Aşı ekleme ve güncellemede ortak tarih kuralları; sorun yoksa null.</summary>
    private static string? AsiHatasi(AsiKaydi asi, EvcilHayvan hayvan)
    {
        if (asi.YapilmaTarihi > Bugun)
            return "Aşının yapıldığı tarih ileri bir tarih olamaz.";
        if (asi.YapilmaTarihi < hayvan.DogumTarihi)
            return $"Aşı tarihi, {hayvan.Ad} adlı hayvanın doğum tarihinden ({hayvan.DogumTarihi:dd.MM.yyyy}) önce olamaz.";
        if (asi.SonrakiDozTarihi is DateOnly sonraki && sonraki <= asi.YapilmaTarihi)
            return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
        return null;
    }

    public async Task<IslemSonucu> AsiSilAsync(int asiId, string sahipId)
    {
        var asi = await db.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvan!.SahipId == sahipId);
        if (asi is null)
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");

        // Hekimin uyguladığı aşı resmi kayıttır; sahibi silemez
        if (asi.VeterinerId is not null)
            return IslemSonucu.Basarisiz("Hekim tarafından girilen aşı kaydı silinemez.");

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Ekleme ve güncellemede ortak iş kuralları.</summary>
    private async Task<IslemSonucu> KontrolEtAsync(EvcilHayvan hayvan)
    {
        hayvan.Ad = hayvan.Ad.Trim();
        hayvan.Irk = hayvan.Irk.Trim();
        hayvan.Notlar = string.IsNullOrWhiteSpace(hayvan.Notlar) ? null : hayvan.Notlar.Trim();

        if (!Enum.IsDefined(hayvan.Tur))
            return IslemSonucu.Basarisiz("Geçerli bir tür seçiniz.");
        if (!Enum.IsDefined(hayvan.Cinsiyet))
            return IslemSonucu.Basarisiz("Geçerli bir cinsiyet seçiniz.");
        if (hayvan.DogumTarihi > Bugun)
            return IslemSonucu.Basarisiz("Doğum tarihi ileri bir tarih olamaz.");
        if (hayvan.DogumTarihi < Bugun.AddYears(-EnYuksekYas))
            return IslemSonucu.Basarisiz($"Doğum tarihi en fazla {EnYuksekYas} yıl öncesi olabilir.");

        // Aynı sahibin aynı adla iki hayvanı olmasın (randevu ekranında karışmasın)
        var aranan = hayvan.Ad.ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
        var ayniAd = await db.EvcilHayvanlar.AnyAsync(h =>
            h.SahipId == hayvan.SahipId && h.Id != hayvan.Id && h.Ad.ToLower() == aranan);
        if (ayniAd)
            return IslemSonucu.Basarisiz($"\"{hayvan.Ad}\" adında kayıtlı bir evcil hayvanınız zaten var.");

        return IslemSonucu.Tamam();
    }
}
