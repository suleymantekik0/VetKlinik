using Microsoft.AspNetCore.Mvc.Rendering;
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
