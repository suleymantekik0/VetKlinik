using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Models.ViewModels;

// Formlar entity yerine bu modellerle çalışır: SahipId formdan alınmaz, giriş yapan kullanıcıdan atanır
// (başkasının adına kayıt açılamaz). Sayısal/tarih alanları nullable + [Required]: boşsa Türkçe mesaj görünür.

public class EvcilHayvanFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Tür")]
    public HayvanTuru? Tur { get; set; }

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(typeof(decimal), "0.01", "200", ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Cinsiyet")]
    public Cinsiyet Cinsiyet { get; set; } = Cinsiyet.Belirtilmemis;

    [StringLength(1000, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar (alerji, kronik rahatsızlık...)")]
    public string? Notlar { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    /// <summary>Düzenlemede mevcut fotoğrafı göstermek için (formdan gelen değere güvenilmez, yalnızca görüntü).</summary>
    public string? MevcutFotografYolu { get; set; }

    public static EvcilHayvanFormModel EntitydenOlustur(EvcilHayvan h) => new()
    {
        Id = h.Id, Ad = h.Ad, Tur = h.Tur, Irk = h.Irk, DogumTarihi = h.DogumTarihi,
        Kilo = h.Kilo, Cinsiyet = h.Cinsiyet, Notlar = h.Notlar, MevcutFotografYolu = h.FotografYolu
    };

    public EvcilHayvan EntityeDonustur(string sahipId) => new()
    {
        Id = Id,
        SahipId = sahipId,
        Ad = Ad,
        Tur = Tur!.Value,
        Irk = Irk,
        DogumTarihi = DogumTarihi!.Value,
        Kilo = Kilo!.Value,
        Cinsiyet = Cinsiyet,
        Notlar = Notlar
    };
}

public class AsiFormModel
{
    /// <summary>Düzenlenen kaydın Id'si; yeni kayıtta 0.</summary>
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? YapilmaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Not")]
    public string? Notlar { get; set; }

    public AsiKaydi EntityeDonustur() => new()
    {
        Id = Id,
        EvcilHayvanId = EvcilHayvanId,
        AsiAdi = AsiAdi,
        YapilmaTarihi = YapilmaTarihi!.Value,
        SonrakiDozTarihi = SonrakiDozTarihi,
        Notlar = Notlar
    };
}

/// <summary>Hayvan detay sayfası: bilgiler, aşı geçmişi ve yeni aşı formu.</summary>
public class EvcilHayvanDetayViewModel
{
    public required EvcilHayvan Hayvan { get; init; }
    public AsiFormModel YeniAsi { get; set; } = new();
    /// <summary>Hekimlerin girdiği muayene notları, yeniden eskiye.</summary>
    public List<Randevu> Muayeneler { get; set; } = [];

    /// <summary>"2 yaş 3 ay" / "5 aylık" / "12 günlük" biçiminde yaş.</summary>
    public static string YasMetni(DateOnly dogum)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day) ay--;
        if (ay <= 0) return $"{Math.Max(0, bugun.DayNumber - dogum.DayNumber)} günlük";
        if (ay < 12) return $"{ay} aylık";
        return ay % 12 == 0 ? $"{ay / 12} yaş" : $"{ay / 12} yaş {ay % 12} ay";
    }
}
