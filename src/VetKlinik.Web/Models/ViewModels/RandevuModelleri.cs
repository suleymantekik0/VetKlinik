using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Models.ViewModels;

/// <summary>Randevu alma formu. Hekim ve saat seçenekleri seçime göre JavaScript ile yüklenir.</summary>
public class RandevuFormModel
{
    /// <summary>Düzenlenen randevu; yeni talepte null.</summary>
    public int? RandevuId { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Hekim seçiniz.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Uygun saatlerden birini seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekime notunuz")]
    public string? SahipNotu { get; set; }

    // Aşağıdakiler formdan gelmez, controller doldurur
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<HizmetSecenegi> Hizmetler { get; set; } = [];

    public RandevuGirdisi GirdiyeDonustur() => new(
        EvcilHayvanId!.Value, HizmetId!.Value, VeterinerId!.Value,
        Tarih!.Value.ToDateTime(Saat!.Value), SahipNotu);
}
