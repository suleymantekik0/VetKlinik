using VetKlinik.Web.Services;

namespace VetKlinik.Web.Models.ViewModels;

/// <summary>
/// Yönetim paneli ve hekim paneli tarafından ortak kullanılan randevu tablosu (_RandevuTablosu).
/// Onay/ret formları Area + Controller ile belirtilen controller'daki Onayla/Reddet eylemlerine gider.
/// </summary>
public class RandevuTablosuModel
{
    public List<RandevuYonetimOgesi> Randevular { get; set; } = [];
    public string Area { get; set; } = string.Empty;
    public string Controller { get; set; } = string.Empty;
    /// <summary>Yönetim panelinde hekim sütunu gösterilir; hekim kendi panelinde zaten kendisini görür.</summary>
    public bool HekimSutunu { get; set; }
    /// <summary>Muayene notu düğmeleri; notu yalnızca hekim girebildiği için yönetim panelinde kapalıdır.</summary>
    public bool MuayeneIslemi { get; set; }
    /// <summary>Sonuçlanmış randevuları silme düğmesi (yalnızca yönetim paneli).</summary>
    public bool SilmeIslemi { get; set; }
    public string BosMesaj { get; set; } = "Randevu bulunamadı.";
    /// <summary>İşlemden sonra dönülecek adres (filtreler korunur).</summary>
    public string? DonusUrl { get; set; }
}
