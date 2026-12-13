using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

/// <summary>Randevu formundaki hizmet seçeneği.</summary>
public record HizmetSecenegi(int Id, string Ad, string KlinikAd, int SureDakika, decimal Ucret);

/// <summary>Seçilen hizmeti verebilen hekim.</summary>
public record HekimSecenegi(int Id, string TamAd, List<string> Uzmanliklar);

/// <summary>Yeni randevu isteği (formdan bağımsız; REST API ve MCP de kullanabilir).</summary>
public record RandevuGirdisi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? SahipNotu);

/// <summary>"Randevularım" listesindeki satır.</summary>
public record RandevuListeOgesi(
    int Id, string HayvanAd, HayvanTuru HayvanTur, string HizmetAd, string HekimAd, string KlinikAd,
    DateTime Baslangic, DateTime Bitis, decimal Ucret, RandevuDurumu Durum,
    string? SahipNotu, string? RedNedeni, bool IptalEdilebilir);

public interface IRandevuServisi
{
    /// <summary>Randevu alınabilen hizmetler: hizmet ve kliniği aktif, en az bir aktif hekimi olanlar.</summary>
    Task<List<HizmetSecenegi>> HizmetSecenekleriAsync();
    Task<List<HekimSecenegi>> HekimSecenekleriAsync(int hizmetId);

    /// <summary>
    /// Hekimin o gün, hizmet süresi kadar boş olduğu başlangıç saatleri. Klinik çalışma saati,
    /// hekim müsaitliği ve hekimin mevcut randevuları birlikte hesaba katılır.
    /// </summary>
    Task<IslemSonucu<List<TimeOnly>>> BosSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih);

    Task<IslemSonucu<int>> OlusturAsync(RandevuGirdisi girdi, string sahipId);
    Task<List<RandevuListeOgesi>> UyeRandevulariAsync(string sahipId);
    Task<IslemSonucu> UyeIptalEtAsync(int randevuId, string sahipId);
}

public class RandevuServisi(ApplicationDbContext db) : IRandevuServisi
{
    /// <summary>Boş saatler bu aralıklarla sunulur (09:00, 09:15, 09:30...).</summary>
    public const int SaatAdimiDakika = 15;
    /// <summary>En fazla bu kadar gün sonrasına randevu alınabilir.</summary>
    public const int EnFazlaGunSonrasi = 60;
    /// <summary>Bugün için en erken bu kadar dakika sonrasına randevu alınabilir.</summary>
    public const int EnAzHazirlikDakika = 30;
    /// <summary>Üye randevusunu başlangıçtan en geç bu kadar saat önce iptal edebilir.</summary>
    public const int IptalSiniriSaat = 2;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Hekimin takviminde yer tutan durumlar (reddedilen/iptal edilen yer tutmaz).</summary>
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    public Task<List<HizmetSecenegi>> HizmetSecenekleriAsync() =>
        db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif && h.Klinik!.Aktif && h.Veterinerler.Any(v => v.Aktif))
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenegi(h.Id, h.Ad, h.Klinik!.Ad, h.SureDakika, h.Ucret))
            .ToListAsync();

    public Task<List<HekimSecenegi>> HekimSecenekleriAsync(int hizmetId) =>
        db.Veterinerler.AsNoTracking()
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId && h.Aktif))
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new HekimSecenegi(
                v.Id, v.Unvan + " " + v.Ad + " " + v.Soyad,
                v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList()))
            .ToListAsync();

    public async Task<IslemSonucu<List<TimeOnly>>> BosSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun)
            return IslemSonucu<List<TimeOnly>>.Basarisiz("Geçmiş bir tarihe randevu alınamaz.");
        if (tarih > bugun.AddDays(EnFazlaGunSonrasi))
            return IslemSonucu<List<TimeOnly>>.Basarisiz($"En fazla {EnFazlaGunSonrasi} gün sonrasına randevu alınabilir.");

        var hizmet = await db.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik).ThenInclude(k => k!.CalismaSaatleri)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null || !hizmet.Aktif || !hizmet.Klinik!.Aktif)
            return IslemSonucu<List<TimeOnly>>.Basarisiz("Seçilen hizmet şu anda randevuya açık değil.");

        var veteriner = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId && v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId));
        if (veteriner is null || veteriner.KlinikId != hizmet.KlinikId)
            return IslemSonucu<List<TimeOnly>>.Basarisiz("Seçilen hekim bu hizmeti vermiyor.");

        var gunAdi = Tr.DateTimeFormat.GetDayName(tarih.DayOfWeek);
        var calisma = hizmet.Klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == tarih.DayOfWeek);
        if (calisma is null || calisma.Kapali)
            return IslemSonucu<List<TimeOnly>>.Basarisiz($"Klinik {gunAdi} günleri kapalı.");

        // Hekimin o günkü müsaitlik aralıkları, kliniğin açık olduğu saatlerle kesiştirilir
        // (klinik saatleri sonradan daraltılmış olabilir).
        var araliklar = veteriner.Musaitlikler
            .Where(m => m.Gun == tarih.DayOfWeek)
            .Select(m => (Bas: Enbuyuk(m.BaslangicSaati, calisma.AcilisSaati), Bit: Enkucuk(m.BitisSaati, calisma.KapanisSaati)))
            .Where(a => a.Bas < a.Bit)
            .OrderBy(a => a.Bas)
            .ToList();
        if (araliklar.Count == 0)
            return IslemSonucu<List<TimeOnly>>.Basarisiz($"{veteriner.TamAd} {gunAdi} günleri randevu kabul etmiyor.");

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var doluAraliklar = await db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId && AktifDurumlar.Contains(r.Durum)
                     && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var enErken = DateTime.Now.AddMinutes(EnAzHazirlikDakika);
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var saatler = new List<TimeOnly>();

        foreach (var (bas, bit) in araliklar)
        {
            // Adımlar saat başına hizalı olsun: 09:10'da başlayan aralıkta ilk seçenek 09:15
            var dakika = (bas.Hour * 60 + bas.Minute + SaatAdimiDakika - 1) / SaatAdimiDakika * SaatAdimiDakika;
            for (var baslangic = gunBasi.AddMinutes(dakika); baslangic + sure <= gunBasi.Add(bit.ToTimeSpan()); baslangic = baslangic.AddMinutes(SaatAdimiDakika))
            {
                if (baslangic < enErken) continue;
                var bitis = baslangic + sure;
                var cakisiyor = doluAraliklar.Any(d => d.BaslangicZamani < bitis && d.BitisZamani > baslangic);
                if (!cakisiyor)
                    saatler.Add(TimeOnly.FromDateTime(baslangic));
            }
        }

        return IslemSonucu<List<TimeOnly>>.Tamam(saatler);
    }

    public async Task<IslemSonucu<int>> OlusturAsync(RandevuGirdisi girdi, string sahipId)
    {
        var hayvan = await db.EvcilHayvanlar.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == girdi.EvcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
            return IslemSonucu<int>.Basarisiz("Evcil hayvan bulunamadı.");

        if (girdi.Baslangic.Second != 0 || girdi.Baslangic.Minute % SaatAdimiDakika != 0)
            return IslemSonucu<int>.Basarisiz("Geçerli bir randevu saati seçiniz.");

        // Kontrol ve kayıt tek işlemde: iki kişi aynı anda aynı saati seçerse ikincisi boş saat bulamaz
        // (SQLite'ta yazma işlemi veritabanını kilitler).
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var tarih = DateOnly.FromDateTime(girdi.Baslangic);
        var bosSaatler = await BosSaatleriGetirAsync(girdi.VeterinerId, girdi.HizmetId, tarih);
        if (!bosSaatler.Basarili)
            return IslemSonucu<int>.Basarisiz(bosSaatler.Hata!);
        if (!bosSaatler.Deger!.Contains(TimeOnly.FromDateTime(girdi.Baslangic)))
            return IslemSonucu<int>.Basarisiz(
                $"{girdi.Baslangic:dd.MM.yyyy HH:mm} artık uygun değil; lütfen başka bir saat seçin.");

        var hizmet = await db.Hizmetler.AsNoTracking().FirstAsync(h => h.Id == girdi.HizmetId);
        var bitis = girdi.Baslangic.AddMinutes(hizmet.SureDakika);

        // Aynı hayvan aynı saatte iki farklı hekimde olamaz
        var hayvanMesgul = await db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == hayvan.Id && AktifDurumlar.Contains(r.Durum)
            && r.BaslangicZamani < bitis && r.BitisZamani > girdi.Baslangic);
        if (hayvanMesgul)
            return IslemSonucu<int>.Basarisiz($"{hayvan.Ad} için bu saatlerle çakışan başka bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = girdi.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicZamani = girdi.Baslangic,
            BitisZamani = bitis,
            // Hizmetin süre ve ücreti sonradan değişse de randevu kendi değerini korur
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = string.IsNullOrWhiteSpace(girdi.SahipNotu) ? null : girdi.SahipNotu.Trim()
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu<int>.Tamam(randevu.Id);
    }

    public async Task<List<RandevuListeOgesi>> UyeRandevulariAsync(string sahipId)
    {
        var iptalSiniri = DateTime.Now.AddHours(IptalSiniriSaat);
        return await db.Randevular.AsNoTracking()
            .Where(r => r.EvcilHayvan!.SahipId == sahipId)
            .OrderByDescending(r => r.BaslangicZamani)
            .Select(r => new RandevuListeOgesi(
                r.Id, r.EvcilHayvan!.Ad, r.EvcilHayvan.Tur, r.Hizmet!.Ad,
                r.Veteriner!.Unvan + " " + r.Veteriner.Ad + " " + r.Veteriner.Soyad, r.Hizmet.Klinik!.Ad,
                r.BaslangicZamani, r.BitisZamani, r.Ucret, r.Durum, r.SahipNotu, r.RedNedeni,
                AktifDurumlar.Contains(r.Durum) && r.BaslangicZamani > iptalSiniri))
            .ToListAsync();
    }

    public async Task<IslemSonucu> UyeIptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu.Basarisiz($"Bu randevu zaten \"{randevu.Durum.GorunenAd()}\" durumunda.");
        if (randevu.BaslangicZamani <= DateTime.Now.AddHours(IptalSiniriSaat))
            return IslemSonucu.Basarisiz(
                $"Randevular en geç {IptalSiniriSaat} saat öncesine kadar iptal edilebilir. Lütfen klinikle iletişime geçin.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private static TimeOnly Enbuyuk(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Enkucuk(TimeOnly a, TimeOnly b) => a < b ? a : b;
}
