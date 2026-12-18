using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

// API entity döndürmez: yalnızca bu DTO'lardaki alanlar dışarı açılır (ör. hekimin giriş e-postası görünmez).

// ---- Yanıtlar ----

public record KlinikDto(int Id, string Ad, string Adres, string Telefon);

public record CalismaSaatiDto(string Gun, bool Kapali, string? Acilis, string? Kapanis);

public record KlinikDetayDto(int Id, string Ad, string Adres, string Telefon, string? Email, List<CalismaSaatiDto> CalismaSaatleri)
{
    public static KlinikDetayDto Olustur(Klinik k) => new(
        k.Id, k.Ad, k.Adres, k.Telefon, k.Email,
        k.CalismaSaatleri.OrderBy(c => ((int)c.Gun + 6) % 7)
            .Select(c => new CalismaSaatiDto(
                ApiBicim.GunAdi(c.Gun), c.Kapali,
                c.Kapali ? null : c.AcilisSaati.ToString("HH:mm"),
                c.Kapali ? null : c.KapanisSaati.ToString("HH:mm")))
            .ToList());
}

/// <summary>GorselYolu site köküne göre adres (ör. /img/hizmetler/asi-uygulamasi.svg).</summary>
public record HizmetDto(int Id, int KlinikId, string Ad, string? Aciklama, int SureDakika, decimal Ucret, bool Aktif, string GorselYolu)
{
    public static HizmetDto Olustur(HizmetListeOgesi h) =>
        new(h.Id, h.KlinikId, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Aktif, h.GorselYolu ?? Hizmet.VarsayilanGorsel);
    public static HizmetDto Olustur(Hizmet h) =>
        new(h.Id, h.KlinikId, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Aktif, h.GorselYolu ?? Hizmet.VarsayilanGorsel);
}

public record HekimDto(int Id, string TamAd, List<string> Uzmanliklar);

public record MusaitlikDto(string Gun, string Baslangic, string Bitis);

public record HekimDetayDto(
    int Id, string TamAd, string? Klinik, string? Biyografi, List<string> Uzmanliklar,
    List<HizmetDto> Hizmetler, List<MusaitlikDto> Musaitlikler)
{
    public static HekimDetayDto Olustur(Veteriner v) => new(
        v.Id, v.TamAd, v.Klinik?.Ad, v.Biyografi,
        v.Uzmanliklar.Select(u => u.Ad).Order().ToList(),
        v.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => HizmetDto.Olustur(h)).ToList(),
        v.Musaitlikler.OrderBy(m => ((int)m.Gun + 6) % 7).ThenBy(m => m.BaslangicSaati)
            .Select(m => new MusaitlikDto(
                ApiBicim.GunAdi(m.Gun), m.BaslangicSaati.ToString("HH:mm"), m.BitisSaati.ToString("HH:mm")))
            .ToList());
}

/// <summary>Boş saat yoksa Mesaj nedenini açıklar (klinik kapalı, hekim çalışmıyor...).</summary>
public record BosSaatlerDto(DateOnly Tarih, List<string> Saatler, string? Mesaj)
{
    public static BosSaatlerDto Olustur(DateOnly tarih, IslemSonucu<List<TimeOnly>> sonuc) => new(
        tarih,
        sonuc.Deger?.Select(s => s.ToString("HH:mm")).ToList() ?? [],
        sonuc.Hata ?? (sonuc.Deger is { Count: 0 } ? "Bu gün için boş saat kalmadı." : null));
}

public record HayvanDto(int Id, string Ad, HayvanTuru Tur, string Irk, DateOnly DogumTarihi, decimal Kilo, Cinsiyet Cinsiyet)
{
    public static HayvanDto Olustur(EvcilHayvanListeOgesi h) => new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Cinsiyet);
}

public record AsiDto(string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? UygulayanHekim);

public record MuayeneDto(DateTime Tarih, string? Hizmet, string? Hekim, string Bulgular, string? Tani, string? Tedavi, decimal? OlculenKilo);

public record HayvanDetayDto(
    int Id, string Ad, HayvanTuru Tur, string Irk, DateOnly DogumTarihi, decimal Kilo, Cinsiyet Cinsiyet,
    string? Notlar, List<AsiDto> Asilar, List<MuayeneDto> Muayeneler)
{
    public static HayvanDetayDto Olustur(EvcilHayvan h, IEnumerable<Randevu> muayeneler) => new(
        h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Cinsiyet, h.Notlar,
        h.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi)
            .Select(a => new AsiDto(a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, a.Veteriner?.TamAd)).ToList(),
        muayeneler.Select(m => new MuayeneDto(
            m.BaslangicZamani, m.Hizmet?.Ad, m.Veteriner?.TamAd,
            m.MuayeneNotu!.Bulgular, m.MuayeneNotu.Tani, m.MuayeneNotu.Tedavi, m.MuayeneNotu.OlculenKilo)).ToList());
}

public record RandevuDto(
    int Id, string Hayvan, string Hizmet, string Hekim, string Klinik, DateTime Baslangic, DateTime Bitis,
    decimal Ucret, RandevuDurumu Durum, string? SahipNotu, string? RedNedeni, bool IptalEdilebilir)
{
    public static RandevuDto Olustur(RandevuListeOgesi r) => new(
        r.Id, r.HayvanAd, r.HizmetAd, r.HekimAd, r.KlinikAd, r.Baslangic, r.Bitis,
        r.Ucret, r.Durum, r.SahipNotu, r.RedNedeni, r.IptalEdilebilir);
}

/// <summary>Seçilen gün ve hizmet için boş saati olan hekimler; kimse yoksa Mesaj nedenini açıklar.</summary>
public record UygunHekimlerDto(int HizmetId, DateOnly Tarih, List<UygunHekimDto> Hekimler, string? Mesaj)
{
    public static UygunHekimlerDto Olustur(int hizmetId, DateOnly tarih, IslemSonucu<List<UygunHekim>> sonuc) => new(
        hizmetId, tarih,
        sonuc.Deger?.Select(h => new UygunHekimDto(h.HekimId, h.TamAd, h.Uzmanliklar,
            h.Saatler.Select(s => s.ToString("HH:mm")).ToList())).ToList() ?? [],
        sonuc.Hata);
}

public record UygunHekimDto(int HekimId, string TamAd, List<string> Uzmanliklar, List<string> Saatler);

// ---- İstekler ----

public class OturumIstegi
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string? Sifre { get; set; }
}

public class HizmetIstegi
{
    [Required(ErrorMessage = "klinikId zorunludur.")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla {1} karakter olabilir.")]
    public string? Ad { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret {1} ile {2} ₺ arasında olmalıdır.")]
    public decimal? Ucret { get; set; }

    public bool Aktif { get; set; } = true;

    public Hizmet EntityeDonustur(int id = 0) => new()
    {
        Id = id, KlinikId = KlinikId!.Value, Ad = Ad!, Aciklama = Aciklama,
        SureDakika = SureDakika!.Value, Ucret = Ucret!.Value, Aktif = Aktif
    };
}

public class HayvanIstegi
{
    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    public string? Ad { get; set; }

    [Required(ErrorMessage = "Tür zorunludur.")]
    public HayvanTuru? Tur { get; set; }

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    public decimal? Kilo { get; set; }

    public Cinsiyet Cinsiyet { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
    public string? Notlar { get; set; }

    public EvcilHayvan EntityeDonustur(string sahipId, int id = 0) => new()
    {
        Id = id, SahipId = sahipId, Ad = Ad!, Tur = Tur!.Value, Irk = Irk!,
        DogumTarihi = DogumTarihi!.Value, Kilo = Kilo!.Value, Cinsiyet = Cinsiyet, Notlar = Notlar
    };
}

/// <summary>Tarih ve saat kliniğin yerel saatiyle ayrı alanlarda alınır (saat dilimi karışıklığı olmasın).</summary>
public class RandevuIstegi
{
    [Required(ErrorMessage = "hayvanId zorunludur.")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "hizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "hekimId zorunludur.")]
    public int? HekimId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat zorunludur.")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    public string? Not { get; set; }

    public RandevuGirdisi GirdiyeDonustur() => new(
        HayvanId!.Value, HizmetId!.Value, HekimId!.Value, Tarih!.Value.ToDateTime(Saat!.Value), Not);
}

public static class ApiBicim
{
    public static string GunAdi(DayOfWeek gun) => CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}
