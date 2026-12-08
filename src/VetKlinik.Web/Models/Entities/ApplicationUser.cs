using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models.Entities;

/// <summary>Identity kullanıcısı. Hayvan sahibi, veteriner ve admin bu tabloda tutulur; rolü ayırır.</summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(50)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    public string AdSoyad => $"{Ad} {Soyad}";

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
