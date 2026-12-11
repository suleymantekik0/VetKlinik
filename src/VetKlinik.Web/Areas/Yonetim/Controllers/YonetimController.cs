using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>
/// Yönetim panelindeki tüm controller'ların tabanı: "Yonetim" alanında çalışır
/// ve yalnızca Admin rolündeki kullanıcılar erişebilir.
/// </summary>
[Area("Yonetim")]
[Authorize(Roles = Roller.Admin)]
public abstract class YonetimController : Controller
{
    protected void Bilgi(string mesaj) => TempData["Bilgi"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;

    /// <summary>
    /// Klinik açılır listesi. Yeni kayıtta yalnızca aktif klinikler sunulur;
    /// düzenleme ve filtrede pasif klinikler de "(pasif)" etiketiyle görünür.
    /// </summary>
    protected static List<SelectListItem> KlinikSecenekleri(
        IEnumerable<KlinikListeOgesi> klinikler, int? seciliId, bool sadeceAktif = true) =>
        klinikler
            .Where(k => !sadeceAktif || k.Aktif || k.Id == seciliId)
            .Select(k => new SelectListItem(k.Aktif ? k.Ad : $"{k.Ad} (pasif)", k.Id.ToString(), k.Id == seciliId))
            .ToList();
}
