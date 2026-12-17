using System.Globalization;

namespace VetKlinik.Web.Models;

public static class ParaBicimi
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Ücreti ₺ ile yazar; kuruş yalnızca varsa gösterilir: ₺750 veya ₺750,50.</summary>
    public static string Tl(this decimal tutar) =>
        tutar.ToString(tutar == decimal.Truncate(tutar) ? "C0" : "C2", Tr);
}
