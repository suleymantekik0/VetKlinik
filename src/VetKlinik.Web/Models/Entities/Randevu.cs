using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Models.Entities;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Hekim")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    /// <summary>Başlangıç + hizmet süresi. Çakışma kontrolü bu aralık üzerinden yapılır.</summary>
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    /// <summary>Randevu anındaki hizmet süresi (hizmet sonradan değişse de kayıt korunur).</summary>
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    /// <summary>Randevu anındaki hizmet ücreti.</summary>
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahip Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }
}

/// <summary>Tamamlanan randevu için hekimin girdiği muayene notu (randevu ile 1-1).</summary>
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [Required(ErrorMessage = "Bulgular zorunludur.")]
    [StringLength(2000)]
    public string Bulgular { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Tanı")]
    public string? Tani { get; set; }

    [StringLength(2000)]
    public string? Tedavi { get; set; }

    [Display(Name = "Ölçülen Kilo (kg)")]
    [Range(0.01, 200)]
    public decimal? OlculenKilo { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
