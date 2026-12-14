using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Models;

public class PanelOzetiViewModel
{
    public int KlinikSayisi { get; set; }
    public int AktifHizmetSayisi { get; set; }
    public int PasifHizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int BugunkuRandevuSayisi { get; set; }
}

/// <summary>Hizmet listesi: filtre değerleri (query string'den) ve sonuçlar.</summary>
public class HizmetListeViewModel
{
    public int? KlinikId { get; set; }
    public string? Arama { get; set; }
    /// <summary>"aktif", "pasif" veya boş (hepsi).</summary>
    public string? Durum { get; set; }

    public List<HizmetListeOgesi> Hizmetler { get; set; } = [];
    public List<SelectListItem> Klinikler { get; set; } = [];

    public bool FiltreVar => KlinikId is not null || !string.IsNullOrWhiteSpace(Arama) || !string.IsNullOrEmpty(Durum);
}

/// <summary>Randevu listesi: filtre değerleri (query string'den) ve sonuçlar.</summary>
public class RandevuListeViewModel
{
    public RandevuDurumu? Durum { get; set; }
    public int? VeterinerId { get; set; }
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }
    public string? Arama { get; set; }

    public int BekleyenSayisi { get; set; }
    public List<SelectListItem> Hekimler { get; set; } = [];
    public RandevuTablosuModel Tablo { get; set; } = new();

    public bool FiltreVar => Durum is not null || VeterinerId is not null || Baslangic is not null
                             || Bitis is not null || !string.IsNullOrWhiteSpace(Arama);
}
