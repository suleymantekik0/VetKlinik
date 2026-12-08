using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    /// <summary>Hayvanın sahibi. Yetkilendirmede "bu hayvan bu kullanıcının mı?" kontrolü bu alanla yapılır.</summary>
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    public HayvanTuru Tur { get; set; }

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Display(Name = "Doğum Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 200, ErrorMessage = "Kilo 0.01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    public Cinsiyet Cinsiyet { get; set; }

    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    [StringLength(1000)]
    public string? Notlar { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
