using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VetKlinik.Web.Models.Enums;

public static class EnumUzantilari
{
    /// <summary>Enum değerinin [Display(Name = ...)] ile verilen Türkçe adı (ör. Kopek → "Köpek").</summary>
    public static string GorunenAd(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? deger.ToString();

    /// <summary>Fotoğrafı olmayan hayvan için türüne göre simge.</summary>
    public static string Ikon(this HayvanTuru tur) => tur switch
    {
        HayvanTuru.Kedi => "🐱",
        HayvanTuru.Kopek => "🐶",
        HayvanTuru.Kus => "🐦",
        HayvanTuru.Kemirgen => "🐹",
        HayvanTuru.Surungen => "🦎",
        _ => "🐾"
    };
}
