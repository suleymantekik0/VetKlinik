using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;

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
}
