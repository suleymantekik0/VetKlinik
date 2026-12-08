using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma...).</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public bool Aktif { get; set; } = true;

    /// <summary>Bu hizmeti verebilen hekimler (çoka-çok).</summary>
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
