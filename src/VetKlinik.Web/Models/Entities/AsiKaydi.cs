using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    [DataType(DataType.Date)]
    public DateOnly YapilmaTarihi { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }

    /// <summary>Aşıyı uygulayan hekim (isteğe bağlı).</summary>
    [Display(Name = "Uygulayan Hekim")]
    public int? VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [StringLength(500)]
    public string? Notlar { get; set; }
}
