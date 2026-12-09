using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Models.ViewModels;

/// <summary>Ana sayfada gösterilen klinik bilgisi, hizmetler ve hekimler.</summary>
public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Veterinerler { get; set; } = [];
}
