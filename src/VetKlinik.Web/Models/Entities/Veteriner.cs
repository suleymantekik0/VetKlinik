using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    /// <summary>Hekimin giriş yaptığı Identity hesabı (Veteriner rolünde).</summary>
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Vet. Hek.";

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    public bool Aktif { get; set; } = true;

    public string TamAd => $"{Unvan} {Ad} {Soyad}";

    public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

/// <summary>Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...</summary>
public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}

/// <summary>Hekimin haftanın bir gününde randevu kabul ettiği zaman aralığı.</summary>
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
