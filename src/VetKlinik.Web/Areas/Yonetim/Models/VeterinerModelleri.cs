using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Models;

/// <summary>Hekim düzenleme formu (ekleme formu bunu genişletir).</summary>
public class VeterinerFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Unvan en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Vet. Hek.";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
    public string? Telefon { get; set; }

    [StringLength(1000, ErrorMessage = "Tanıtım yazısı en fazla {1} karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Display(Name = "Aktif (randevu alınabilir, ana sayfada görünür)")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> UzmanlikIdleri { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> HizmetIdleri { get; set; } = [];

    // --- Formdan gelmez, controller doldurur ---
    public string? HesapEmail { get; set; }
    public List<SelectListItem> Klinikler { get; set; } = [];
    public List<UzmanlikListeOgesi> TumUzmanliklar { get; set; } = [];
    public List<HizmetListeOgesi> TumHizmetler { get; set; } = [];

    public static T EntitydenOlustur<T>(Veteriner v) where T : VeterinerFormModel, new() => new()
    {
        Id = v.Id, KlinikId = v.KlinikId, Ad = v.Ad, Soyad = v.Soyad, Unvan = v.Unvan,
        Telefon = v.Telefon, Biyografi = v.Biyografi, Aktif = v.Aktif,
        UzmanlikIdleri = v.Uzmanliklar.Select(u => u.Id).ToList(),
        HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList(),
        HesapEmail = v.Kullanici?.Email
    };

    public VeterinerGirdisi GirdiyeDonustur() => new(
        Id, KlinikId!.Value, Ad, Soyad, Unvan, Telefon, Biyografi, Aktif,
        UzmanlikIdleri.Distinct().ToList(), HizmetIdleri.Distinct().ToList());
}

/// <summary>Yeni hekim formu: hekimin giriş yapacağı hesap bilgileri de alınır.</summary>
public class VeterinerEklemeModel : VeterinerFormModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100, ErrorMessage = "E-posta en fazla {1} karakter olabilir.")]
    [Display(Name = "Giriş e-postası")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "İlk şifre")]
    public string Sifre { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}

/// <summary>Hekimin haftalık müsaitlik formu: her satır bir gün + saat aralığı.</summary>
public class MusaitlikFormModel
{
    public int VeterinerId { get; set; }
    public string VeterinerAd { get; set; } = string.Empty;
    public List<MusaitlikSatiri> Araliklar { get; set; } = [];

    /// <summary>Kliniğin çalışma saatleri (bilgi amaçlı gösterilir; JS de kullanır).</summary>
    public List<KlinikCalismaSaati> KlinikSaatleri { get; set; } = [];

    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static IEnumerable<DayOfWeek> HaftaPazartesidenBaslar() =>
        Enum.GetValues<DayOfWeek>().OrderBy(g => ((int)g + 6) % 7);

    public static MusaitlikFormModel EntitydenOlustur(Veteriner v) => new()
    {
        VeterinerId = v.Id,
        VeterinerAd = v.TamAd,
        Araliklar = v.Musaitlikler
            .OrderBy(m => ((int)m.Gun + 6) % 7).ThenBy(m => m.BaslangicSaati)
            .Select(m => new MusaitlikSatiri { Gun = m.Gun, Baslangic = m.BaslangicSaati, Bitis = m.BitisSaati })
            .ToList()
    };

    public List<MusaitlikGirdisi> GirdilereDonustur() =>
        Araliklar.Select(a => new MusaitlikGirdisi(a.Gun!.Value, a.Baslangic!.Value, a.Bitis!.Value)).ToList();
}

public class MusaitlikSatiri : IValidatableObject
{
    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek? Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? Baslangic { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? Bitis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Baslangic is not null && Bitis is not null && Baslangic >= Bitis)
            yield return new ValidationResult("Bitiş saati başlangıçtan sonra olmalıdır.", [nameof(Bitis)]);
    }
}

/// <summary>Uzmanlık alanı ekleme/düzenleme formu.</summary>
public class UzmanlikFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;
}

public class VeterinerListeViewModel
{
    public int? KlinikId { get; set; }
    public int? UzmanlikId { get; set; }
    public string? Arama { get; set; }
    public string? Durum { get; set; }

    public List<VeterinerListeOgesi> Veterinerler { get; set; } = [];
    public List<SelectListItem> Klinikler { get; set; } = [];
    public List<SelectListItem> Uzmanliklar { get; set; } = [];

    public bool FiltreVar => KlinikId is not null || UzmanlikId is not null
                             || !string.IsNullOrWhiteSpace(Arama) || !string.IsNullOrEmpty(Durum);
}

public class UzmanlikListeViewModel
{
    public List<UzmanlikListeOgesi> Uzmanliklar { get; set; } = [];
    /// <summary>Sayfanın üstündeki "yeni uzmanlık" formu.</summary>
    public UzmanlikFormModel Yeni { get; set; } = new();
}
