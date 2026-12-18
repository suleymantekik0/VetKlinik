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
    string? SahipNotu, string? RedNedeni, bool IptalEdilebilir, bool MuayeneNotuVar, bool Duzenlenebilir);

/// <summary>Seçilen gün ve hizmet için en az bir boş saati olan hekim.</summary>
public record UygunHekim(int HekimId, string TamAd, List<string> Uzmanliklar, List<TimeOnly> Saatler);

/// <summary>Hizmet bazında randevu sayıları ve ciro (yalnızca tamamlanan randevular ciroya girer).</summary>
public record HizmetRaporOgesi(
    int HizmetId, string HizmetAd, int ToplamRandevu, int Bekleyen, int Onaylanan,
    int Tamamlanan, int IptalVeRet, decimal Ciro);

/// <summary>Yönetim ve hekim ekranlarındaki randevu satırı (sahip iletişim bilgileriyle).</summary>
public record RandevuYonetimOgesi(
    int Id, DateTime Baslangic, DateTime Bitis, RandevuDurumu Durum,
    string HizmetAd, int HekimId, string HekimAd,
    string HayvanAd, HayvanTuru HayvanTur, string HayvanIrk,
    string SahipAd, string? SahipEmail, string? SahipTelefon,
    decimal Ucret, string? SahipNotu, string? RedNedeni, DateTime OlusturmaTarihi)
{
    /// <summary>Bekleyen ve zamanı henüz gelmemiş randevu onaylanabilir ya da reddedilebilir.</summary>
    public bool KararBekliyor => Durum == RandevuDurumu.Bekliyor && Baslangic > DateTime.Now;
    /// <summary>Onaylanmış ve zamanı gelmemiş randevuyu klinik iptal edebilir.</summary>
    public bool KlinikIptalEdebilir => Durum == RandevuDurumu.Onaylandi && Baslangic > DateTime.Now;
    /// <summary>Saati gelmiş onaylı randevu: hekim muayene notunu girip tamamlayabilir.</summary>
    public bool MuayeneBekliyor => Durum == RandevuDurumu.Onaylandi && Baslangic <= DateTime.Now;
    /// <summary>Zamanı geçtiği halde kimsenin karar vermediği talep.</summary>
    public bool SuresiGecti => Durum == RandevuDurumu.Bekliyor && Baslangic <= DateTime.Now;
    /// <summary>Sonuçlanmış kayıt (reddedilen, iptal edilen, süresi geçen) yönetici tarafından silinebilir.</summary>
    public bool Silinebilir => Durum is RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi || SuresiGecti;
}

/// <summary>Yönetim/hekim randevu listesi filtreleri. Boş bırakılan alan filtrelenmez.</summary>
public record RandevuFiltresi(
    RandevuDurumu? Durum = null, int? VeterinerId = null,
    DateOnly? Baslangic = null, DateOnly? Bitis = null, string? Arama = null);

public interface IRandevuServisi
{
    /// <summary>Randevu alınabilen hizmetler: hizmet ve kliniği aktif, en az bir aktif hekimi olanlar.</summary>
    Task<List<HizmetSecenegi>> HizmetSecenekleriAsync();
    Task<List<HekimSecenegi>> HekimSecenekleriAsync(int hizmetId);

    /// <summary>
    /// Hekimin o gün, hizmet süresi kadar boş olduğu başlangıç saatleri. Klinik çalışma saati,
    /// hekim müsaitliği ve hekimin mevcut randevuları birlikte hesaba katılır.
    /// haricRandevuId verilirse (düzenlenen randevu) o randevunun kendi saati dolu sayılmaz.
    /// </summary>
    Task<IslemSonucu<List<TimeOnly>>> BosSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih, int? haricRandevuId = null);

    /// <summary>Hizmeti veren ve o gün en az bir boş saati olan hekimler, boş saatleriyle.</summary>
    Task<IslemSonucu<List<UygunHekim>>> UygunHekimlerAsync(int hizmetId, DateOnly tarih);

    Task<IslemSonucu<int>> OlusturAsync(RandevuGirdisi girdi, string sahipId);
    Task<List<RandevuListeOgesi>> UyeRandevulariAsync(string sahipId);
    Task<IslemSonucu> UyeIptalEtAsync(int randevuId, string sahipId);

    /// <summary>Düzenleme formu için randevunun mevcut değerleri; randevu üyenin değilse veya düzenlenemiyorsa null.</summary>
    Task<RandevuGirdisi?> UyeDuzenlemeGirdisiAsync(int randevuId, string sahipId);
    /// <summary>Onay bekleyen talebin hayvanını, hizmetini, hekimini veya zamanını değiştirir (kurallar yeni randevuyla aynı).</summary>
    Task<IslemSonucu> UyeGuncelleAsync(int randevuId, RandevuGirdisi girdi, string sahipId);

    // ---- Yönetim ve hekim işlemleri ----
    // hekimId verilirse işlem yalnızca o hekimin randevusunda yapılır (hekim paneli);
    // null ise yönetici tüm randevularda işlem yapabilir.

    Task<List<RandevuYonetimOgesi>> ListeleAsync(RandevuFiltresi filtre);
    Task<int> BekleyenSayisiAsync(int? hekimId = null);
    Task<IslemSonucu> OnaylaAsync(int randevuId, int? hekimId = null);
    /// <summary>Bekleyen talebi reddeder ya da onaylı randevuyu klinik adına iptal eder; neden zorunludur.</summary>
    Task<IslemSonucu> ReddetAsync(int randevuId, string neden, int? hekimId = null);
    /// <summary>Yönetici: sonuçlanmış (reddedilmiş, iptal edilmiş, süresi geçmiş) randevu kaydını siler.</summary>
    Task<IslemSonucu> SilAsync(int randevuId);

    /// <summary>Hizmet bazında randevu sayısı ve ciro; tarih aralığı randevu gününe göre süzülür.</summary>
    Task<List<HizmetRaporOgesi>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis);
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

    public async Task<IslemSonucu<List<UygunHekim>>> UygunHekimlerAsync(int hizmetId, DateOnly tarih)
    {
        var hekimler = await HekimSecenekleriAsync(hizmetId);
        if (hekimler.Count == 0)
            return IslemSonucu<List<UygunHekim>>.Basarisiz("Bu hizmeti veren aktif hekim yok.");

        var uygunlar = new List<UygunHekim>();
        var hatalar = new List<string>();
        foreach (var h in hekimler)
        {
            var saatler = await BosSaatleriGetirAsync(h.Id, hizmetId, tarih);
            if (!saatler.Basarili) hatalar.Add(saatler.Hata!);
            else if (saatler.Deger!.Count > 0) uygunlar.Add(new UygunHekim(h.Id, h.TamAd, h.Uzmanliklar, saatler.Deger));
        }
        if (uygunlar.Count > 0)
            return IslemSonucu<List<UygunHekim>>.Tamam(uygunlar);

        // Herkes için aynı neden varsa (klinik kapalı, geçmiş tarih...) o neden açıklanır
        return IslemSonucu<List<UygunHekim>>.Basarisiz(
            hatalar.Count == hekimler.Count && hatalar.Distinct().Count() == 1
                ? hatalar[0]
                : "Bu gün için boş saati olan hekim yok; başka bir gün deneyin.");
    }

    public async Task<IslemSonucu<List<TimeOnly>>> BosSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih, int? haricRandevuId = null)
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
                     && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi
                     && r.Id != haricRandevuId)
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
        // Kontrol ve kayıt tek işlemde: iki kişi aynı anda aynı saati seçerse ikincisi boş saat bulamaz
        // (SQLite'ta yazma işlemi veritabanını kilitler).
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var kontrol = await GirdiyiKontrolEtAsync(girdi, sahipId, haricRandevuId: null);
        if (!kontrol.Basarili)
            return IslemSonucu<int>.Basarisiz(kontrol.Hata!);

        var randevu = new Randevu { Durum = RandevuDurumu.Bekliyor };
        GirdiyiUygula(randevu, girdi, kontrol.Deger!);
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu<int>.Tamam(randevu.Id);
    }

    public async Task<RandevuGirdisi?> UyeDuzenlemeGirdisiAsync(int randevuId, string sahipId)
    {
        var randevu = await db.Randevular.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        return randevu is null || DuzenlemeEngeli(randevu) is not null
            ? null
            : new RandevuGirdisi(randevu.EvcilHayvanId, randevu.HizmetId, randevu.VeterinerId, randevu.BaslangicZamani, randevu.SahipNotu);
    }

    public async Task<IslemSonucu> UyeGuncelleAsync(int randevuId, RandevuGirdisi girdi, string sahipId)
    {
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var randevu = await db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");
        if (DuzenlemeEngeli(randevu) is { } engel)
            return IslemSonucu.Basarisiz(engel);

        // Randevunun kendi saati dolu sayılmaz: aynı saatte yalnızca notu değiştirmek de mümkün
        var kontrol = await GirdiyiKontrolEtAsync(girdi, sahipId, haricRandevuId: randevu.Id);
        if (!kontrol.Basarili)
            return IslemSonucu.Basarisiz(kontrol.Hata!);

        GirdiyiUygula(randevu, girdi, kontrol.Deger!);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Yalnızca onay bekleyen ve iptal süresi dolmamış talep değiştirilebilir; null ise düzenlenebilir.</summary>
    private static string? DuzenlemeEngeli(Randevu r) =>
        r.Durum != RandevuDurumu.Bekliyor
            ? $"Yalnızca onay bekleyen talepler değiştirilebilir (bu randevu: {r.Durum.GorunenAd()}). Gerekirse iptal edip yeni randevu alın."
            : r.BaslangicZamani <= DateTime.Now.AddHours(IptalSiniriSaat)
                ? $"Randevular en geç {IptalSiniriSaat} saat öncesine kadar değiştirilebilir."
                : null;

    /// <summary>Yeni ve düzenlenen randevu için ortak kurallar: hayvan üyenin mi, saat boş mu, hayvan o saatte başka randevuda mı.</summary>
    private async Task<IslemSonucu<Hizmet>> GirdiyiKontrolEtAsync(RandevuGirdisi girdi, string sahipId, int? haricRandevuId)
    {
        var hayvan = await db.EvcilHayvanlar.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == girdi.EvcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
            return IslemSonucu<Hizmet>.Basarisiz("Evcil hayvan bulunamadı.");

        if (girdi.Baslangic.Second != 0 || girdi.Baslangic.Minute % SaatAdimiDakika != 0)
            return IslemSonucu<Hizmet>.Basarisiz("Geçerli bir randevu saati seçiniz.");

        var tarih = DateOnly.FromDateTime(girdi.Baslangic);
        var bosSaatler = await BosSaatleriGetirAsync(girdi.VeterinerId, girdi.HizmetId, tarih, haricRandevuId);
        if (!bosSaatler.Basarili)
            return IslemSonucu<Hizmet>.Basarisiz(bosSaatler.Hata!);
        if (!bosSaatler.Deger!.Contains(TimeOnly.FromDateTime(girdi.Baslangic)))
            return IslemSonucu<Hizmet>.Basarisiz(
                $"{girdi.Baslangic:dd.MM.yyyy HH:mm} artık uygun değil; lütfen başka bir saat seçin.");

        var hizmet = await db.Hizmetler.AsNoTracking().FirstAsync(h => h.Id == girdi.HizmetId);
        var bitis = girdi.Baslangic.AddMinutes(hizmet.SureDakika);

        // Aynı hayvan aynı saatte iki farklı hekimde olamaz
        var hayvanMesgul = await db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == hayvan.Id && AktifDurumlar.Contains(r.Durum) && r.Id != haricRandevuId
            && r.BaslangicZamani < bitis && r.BitisZamani > girdi.Baslangic);
        if (hayvanMesgul)
            return IslemSonucu<Hizmet>.Basarisiz($"{hayvan.Ad} için bu saatlerle çakışan başka bir randevu var.");

        return IslemSonucu<Hizmet>.Tamam(hizmet);
    }

    private static void GirdiyiUygula(Randevu randevu, RandevuGirdisi girdi, Hizmet hizmet)
    {
        randevu.EvcilHayvanId = girdi.EvcilHayvanId;
        randevu.VeterinerId = girdi.VeterinerId;
        randevu.HizmetId = hizmet.Id;
        randevu.BaslangicZamani = girdi.Baslangic;
        randevu.BitisZamani = girdi.Baslangic.AddMinutes(hizmet.SureDakika);
        // Hizmetin süre ve ücreti sonradan değişse de randevu kendi değerini korur
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        randevu.SahipNotu = string.IsNullOrWhiteSpace(girdi.SahipNotu) ? null : girdi.SahipNotu.Trim();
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
                AktifDurumlar.Contains(r.Durum) && r.BaslangicZamani > iptalSiniri,
                r.MuayeneNotu != null,
                r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > iptalSiniri))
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

    public async Task<List<RandevuYonetimOgesi>> ListeleAsync(RandevuFiltresi filtre)
    {
        var sorgu = db.Randevular.AsNoTracking().AsQueryable();

        if (filtre.Durum is RandevuDurumu durum)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (filtre.VeterinerId is int hekimId)
            sorgu = sorgu.Where(r => r.VeterinerId == hekimId);
        if (filtre.Baslangic is DateOnly bas)
        {
            var basZamani = bas.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= basZamani);
        }
        if (filtre.Bitis is DateOnly bit)
        {
            var bitZamani = bit.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitZamani);
        }
        if (!string.IsNullOrWhiteSpace(filtre.Arama))
        {
            var aranan = filtre.Arama.Trim().ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
            sorgu = sorgu.Where(r =>
                r.EvcilHayvan!.Ad.ToLower().Contains(aranan) ||
                (r.EvcilHayvan.Sahip!.Ad + " " + r.EvcilHayvan.Sahip.Soyad).ToLower().Contains(aranan) ||
                r.EvcilHayvan.Sahip.Email!.ToLower().Contains(aranan));
        }

        return await sorgu
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new RandevuYonetimOgesi(
                r.Id, r.BaslangicZamani, r.BitisZamani, r.Durum,
                r.Hizmet!.Ad, r.VeterinerId, r.Veteriner!.Unvan + " " + r.Veteriner.Ad + " " + r.Veteriner.Soyad,
                r.EvcilHayvan!.Ad, r.EvcilHayvan.Tur, r.EvcilHayvan.Irk,
                r.EvcilHayvan.Sahip!.Ad + " " + r.EvcilHayvan.Sahip.Soyad,
                r.EvcilHayvan.Sahip.Email, r.EvcilHayvan.Sahip.PhoneNumber,
                r.Ucret, r.SahipNotu, r.RedNedeni, r.OlusturmaTarihi))
            .ToListAsync();
    }

    public Task<int> BekleyenSayisiAsync(int? hekimId = null)
    {
        var simdi = DateTime.Now;
        return db.Randevular.CountAsync(r =>
            r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi &&
            (hekimId == null || r.VeterinerId == hekimId));
    }

    public async Task<IslemSonucu> OnaylaAsync(int randevuId, int? hekimId = null)
    {
        var randevu = await YetkiliRandevuAsync(randevuId, hekimId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Basarisiz($"Yalnızca bekleyen randevular onaylanabilir (bu randevu: {randevu.Durum.GorunenAd()}).");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu.Basarisiz("Randevu saati geçtiği için onaylanamaz.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RedNedeni = null;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> ReddetAsync(int randevuId, string neden, int? hekimId = null)
    {
        neden = neden?.Trim() ?? string.Empty;
        if (neden.Length == 0)
            return IslemSonucu.Basarisiz("Ret veya iptal nedeni yazılmalıdır; bu not hayvan sahibine gösterilir.");
        if (neden.Length > 500)
            return IslemSonucu.Basarisiz("Neden en fazla 500 karakter olabilir.");

        var randevu = await YetkiliRandevuAsync(randevuId, hekimId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        // Bekleyen talep reddedilir, onaylı randevu iptal edilir; diğer durumlar kesinleşmiştir.
        // Saati geçmiş bekleyen talep de reddedilebilir (listeden temizlemek için).
        RandevuDurumu? yeniDurum = randevu.Durum switch
        {
            RandevuDurumu.Bekliyor => RandevuDurumu.Reddedildi,
            RandevuDurumu.Onaylandi => RandevuDurumu.IptalEdildi,
            _ => null
        };
        if (yeniDurum is null)
            return IslemSonucu.Basarisiz($"Bu randevu zaten \"{randevu.Durum.GorunenAd()}\" durumunda.");
        if (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu.Basarisiz("Saati geçmiş onaylı randevu iptal edilemez.");

        randevu.Durum = yeniDurum.Value;
        randevu.RedNedeni = neden;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int randevuId)
    {
        var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        // Tamamlanan randevu muayene kaydıdır; aktif randevu önce reddedilmeli/iptal edilmeli (sahibi nedeni görsün)
        var sonuclanmis = randevu.Durum is RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi
                          || randevu.Durum == RandevuDurumu.Bekliyor && randevu.BaslangicZamani <= DateTime.Now;
        if (!sonuclanmis)
            return IslemSonucu.Basarisiz(randevu.Durum == RandevuDurumu.Tamamlandi
                ? "Tamamlanan randevu muayene kaydı içerdiği için silinemez."
                : "Aktif randevu silinemez; önce reddedin veya iptal edin.");

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<List<HizmetRaporOgesi>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = db.Randevular.AsNoTracking().AsQueryable();
        if (baslangic is DateOnly bas)
        {
            var basZamani = bas.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= basZamani);
        }
        if (bitis is DateOnly bit)
        {
            var bitZamani = bit.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitZamani);
        }

        // Süzme veritabanında yapılır; SQLite decimal toplamayı desteklemediği için gruplama bellekte
        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAd = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAd })
            .Select(g => new HizmetRaporOgesi(
                g.Key.HizmetId, g.Key.HizmetAd, g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Count(r => r.Durum is RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi),
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(r => r.Ciro).ThenByDescending(r => r.ToplamRandevu).ThenBy(r => r.HizmetAd)
            .ToList();
    }

    private Task<Randevu?> YetkiliRandevuAsync(int randevuId, int? hekimId) =>
        db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId && (hekimId == null || r.VeterinerId == hekimId));

    private static TimeOnly Enbuyuk(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Enkucuk(TimeOnly a, TimeOnly b) => a < b ? a : b;
}
