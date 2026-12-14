using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Models.ViewModels;

public class HekimPaneliViewModel
{
    public required Veteriner Hekim { get; init; }
    public int YaklasanGunSayisi { get; init; }
    public RandevuTablosuModel Bekleyenler { get; init; } = new();
    public RandevuTablosuModel Bugun { get; init; } = new();
    public RandevuTablosuModel Yaklasan { get; init; } = new();
}
