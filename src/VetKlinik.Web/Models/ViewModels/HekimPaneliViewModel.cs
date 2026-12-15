using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Models.ViewModels;

public class HekimPaneliViewModel
{
    public required Veteriner Hekim { get; init; }
    public int YaklasanGunSayisi { get; init; }
    public RandevuTablosuModel Bekleyenler { get; init; } = new();
    /// <summary>Saati gelmiş, muayene notu girilmemiş onaylı randevular (önceki günler dahil).</summary>
    public RandevuTablosuModel NotBekleyenler { get; init; } = new();
    public int TamamlananGunSayisi { get; init; }
    public RandevuTablosuModel Tamamlananlar { get; init; } = new();
    public RandevuTablosuModel Bugun { get; init; } = new();
    public RandevuTablosuModel Yaklasan { get; init; } = new();
}
