using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Enums;

/// <summary>Randevunun yaşam döngüsündeki durumu.</summary>
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}

public enum HayvanTuru
{
    [Display(Name = "Kedi")] Kedi = 0,
    [Display(Name = "Köpek")] Kopek = 1,
    [Display(Name = "Kuş")] Kus = 2,
    [Display(Name = "Kemirgen")] Kemirgen = 3,
    [Display(Name = "Sürüngen")] Surungen = 4,
    [Display(Name = "Diğer")] Diger = 5
}

public enum Cinsiyet
{
    [Display(Name = "Belirtilmemiş")] Belirtilmemis = 0,
    [Display(Name = "Erkek")] Erkek = 1,
    [Display(Name = "Dişi")] Disi = 2
}
