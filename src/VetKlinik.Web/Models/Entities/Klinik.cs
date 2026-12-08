using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone, StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    public bool Aktif { get; set; } = true;

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; } = new List<KlinikCalismaSaati>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}

/// <summary>Kliniğin haftanın bir günü için açılış-kapanış saati.</summary>
public class KlinikCalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly KapanisSaati { get; set; }

    [Display(Name = "Kapalı")]
    public bool Kapali { get; set; }
}
