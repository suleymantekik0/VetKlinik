using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Models;

// Formlar entity yerine bu modellerle çalışır: yalnızca formda bulunan alanlar bağlanır (overposting önlenir).
// Sayısal alanlar nullable + [Required] tutuldu; böylece boş bırakıldığında Türkçe mesaj görünür.

public class KlinikFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100, ErrorMessage = "E-posta en fazla {1} karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Display(Name = "Aktif (ana sayfada ve randevu ekranında görünür)")]
    public bool Aktif { get; set; } = true;

    public static KlinikFormModel EntitydenOlustur(Klinik k) => new()
    {
        Id = k.Id, Ad = k.Ad, Adres = k.Adres, Telefon = k.Telefon, Email = k.Email, Aktif = k.Aktif
    };

    public Klinik EntityeDonustur() => new()
    {
        Id = Id,
        Ad = Ad.Trim(),
        Adres = Adres.Trim(),
        Telefon = Telefon.Trim(),
        Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
        Aktif = Aktif
    };
}

public class HizmetFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0 ile 100.000 ₺ arasında olmalıdır.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Ücret (₺)")]
    public decimal? Ucret { get; set; }

    [Display(Name = "Aktif (randevu alınabilir)")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Görsel")]
    public IFormFile? Gorsel { get; set; }

    [Display(Name = "Görseli kaldır")]
    public bool GorseliKaldir { get; set; }

    /// <summary>Düzenleme ekranında gösterilen mevcut görsel (formdan gelmez).</summary>
    public string? MevcutGorselYolu { get; set; }

    /// <summary>Klinik açılır listesi (formdan gelmez, controller doldurur).</summary>
    public List<SelectListItem> Klinikler { get; set; } = [];

    public static HizmetFormModel EntitydenOlustur(Hizmet h) => new()
    {
        Id = h.Id, KlinikId = h.KlinikId, Ad = h.Ad, Aciklama = h.Aciklama,
        SureDakika = h.SureDakika, Ucret = h.Ucret, Aktif = h.Aktif, MevcutGorselYolu = h.GorselYolu
    };

    public Hizmet EntityeDonustur() => new()
    {
        Id = Id,
        KlinikId = KlinikId!.Value,
        Ad = Ad.Trim(),
        Aciklama = string.IsNullOrWhiteSpace(Aciklama) ? null : Aciklama.Trim(),
        SureDakika = SureDakika!.Value,
        Ucret = Ucret!.Value,
        Aktif = Aktif
    };
}

/// <summary>Haftalık çalışma saatleri formu (7 satır).</summary>
public class CalismaSaatleriFormModel
{
    public int KlinikId { get; set; }
    public string KlinikAd { get; set; } = string.Empty;
    public List<CalismaSaatiSatiri> Gunler { get; set; } = [];

    /// <summary>Pazartesiden başlayan 7 günlük liste (kayıt olmayan gün "kapalı" gelir).</summary>
    public static CalismaSaatleriFormModel EntitydenOlustur(Klinik k)
    {
        var model = new CalismaSaatleriFormModel { KlinikId = k.Id, KlinikAd = k.Ad };
        foreach (var gun in HaftaPazartesidenBaslar())
        {
            var kayit = k.CalismaSaatleri.FirstOrDefault(c => c.Gun == gun);
            model.Gunler.Add(kayit is null || kayit.Kapali
                ? new CalismaSaatiSatiri { Gun = gun, Kapali = true }
                : new CalismaSaatiSatiri { Gun = gun, Acilis = kayit.AcilisSaati, Kapanis = kayit.KapanisSaati });
        }
        return model;
    }

    public static IEnumerable<DayOfWeek> HaftaPazartesidenBaslar() =>
        Enum.GetValues<DayOfWeek>().OrderBy(g => ((int)g + 6) % 7);

    public List<CalismaSaatiGirdisi> GirdilereDonustur() =>
        Gunler.Select(g => new CalismaSaatiGirdisi(g.Gun, g.Kapali, g.Acilis, g.Kapanis)).ToList();
}

public class CalismaSaatiSatiri : IValidatableObject
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Kapalı")]
    public bool Kapali { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly? Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly? Kapanis { get; set; }

    public string GunAdi => CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(Gun);

    // Sunucu tarafı çapraz alan doğrulaması (istemci tarafı karşılığı calisma-saatleri.js içinde)
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Kapali) yield break;

        if (Acilis is null || Kapanis is null)
            // Tek alana bağlanır; iki alana bağlansa doğrulama özetinde mesaj iki kez görünür
            yield return new ValidationResult($"{GunAdi}: açılış ve kapanış saati girilmelidir.",
                [nameof(Acilis)]);
        else if (Acilis >= Kapanis)
            yield return new ValidationResult($"{GunAdi}: kapanış saati açılıştan sonra olmalıdır.",
                [nameof(Kapanis)]);
    }
}
