using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Models.ViewModels;

/// <summary>Hekimin doldurduğu muayene formu.</summary>
public class MuayeneFormModel
{
    [Required(ErrorMessage = "Bulgular zorunludur.")]
    [StringLength(2000, ErrorMessage = "Bulgular en fazla {1} karakter olabilir.")]
    public string Bulgular { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Tanı en fazla {1} karakter olabilir.")]
    [Display(Name = "Tanı")]
    public string? Tani { get; set; }

    [StringLength(2000, ErrorMessage = "Tedavi en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi ve öneriler")]
    public string? Tedavi { get; set; }

    [Range(typeof(decimal), "0.01", "200", ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Ölçülen Kilo")]
    public decimal? OlculenKilo { get; set; }

    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulanan Aşı")]
    public string? AsiAdi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public static MuayeneFormModel EntitydenOlustur(MuayeneNotu? n) => n is null ? new() : new()
    {
        Bulgular = n.Bulgular, Tani = n.Tani, Tedavi = n.Tedavi, OlculenKilo = n.OlculenKilo
    };

    public MuayeneGirdisi GirdiyeDonustur(int randevuId) => new(
        randevuId, Bulgular, Tani, Tedavi, OlculenKilo,
        string.IsNullOrWhiteSpace(AsiAdi) && SonrakiDozTarihi is null
            ? null
            : new MuayeneAsiGirdisi(AsiAdi ?? string.Empty, SonrakiDozTarihi));
}

/// <summary>Hekimin muayene sayfası: hasta bilgisi, önceki muayeneler ve form.</summary>
public class MuayeneSayfasiViewModel
{
    public required Randevu Randevu { get; init; }
    public required MuayeneFormModel Form { get; init; }
    public List<Randevu> OncekiMuayeneler { get; init; } = [];
    public bool Duzenleme => Randevu.Durum == RandevuDurumu.Tamamlandi;
}
