using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Hekimin kendi randevuları: onay bekleyen talepler, bugünkü program ve yaklaşan randevular.
/// Hekim yalnızca kendisine ait randevuları görür ve onaylar/reddeder (servise hekim Id'si verilir).
/// </summary>
[Authorize(Roles = Roller.Veteriner)]
public class HekimPaneliController(
    IRandevuServisi randevuServisi,
    IVeterinerServisi veterinerServisi,
    UserManager<ApplicationUser> userManager) : Controller
{
    private const int YaklasanGunSayisi = 14;

    public async Task<IActionResult> Index()
    {
        var hekim = await veterinerServisi.KullaniciyaGoreGetirAsync(userManager.GetUserId(User)!);
        if (hekim is null)
            return View("HesapBagliDegil");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var donus = Url.Action(nameof(Index));

        RandevuTablosuModel Tablo(List<RandevuYonetimOgesi> liste, string bosMesaj) => new()
        {
            Randevular = liste, Area = "", Controller = "HekimPaneli", BosMesaj = bosMesaj, DonusUrl = donus
        };

        var bekleyenler = (await randevuServisi.ListeleAsync(new RandevuFiltresi(RandevuDurumu.Bekliyor, hekim.Id, bugun)))
            .Where(r => r.KararBekliyor).ToList();
        var bugunku = await randevuServisi.ListeleAsync(new RandevuFiltresi(null, hekim.Id, bugun, bugun));
        var yaklasan = await randevuServisi.ListeleAsync(
            new RandevuFiltresi(RandevuDurumu.Onaylandi, hekim.Id, bugun.AddDays(1), bugun.AddDays(YaklasanGunSayisi)));

        return View(new HekimPaneliViewModel
        {
            Hekim = hekim,
            YaklasanGunSayisi = YaklasanGunSayisi,
            Bekleyenler = Tablo(bekleyenler, "Onay bekleyen randevu talebi yok."),
            Bugun = Tablo(bugunku, "Bugün için randevunuz yok."),
            Yaklasan = Tablo(yaklasan, $"Önümüzdeki {YaklasanGunSayisi} gün için onaylı randevu yok.")
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var hekimId = await HekimIdAsync();
        if (hekimId is null) return Forbid();

        var sonuc = await randevuServisi.OnaylaAsync(id, hekimId);
        if (sonuc.Basarili) TempData["Bilgi"] = "Randevu onaylandı.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden)
    {
        var hekimId = await HekimIdAsync();
        if (hekimId is null) return Forbid();

        var sonuc = await randevuServisi.ReddetAsync(id, neden ?? string.Empty, hekimId);
        if (sonuc.Basarili) TempData["Bilgi"] = "Randevu reddedildi / iptal edildi; neden hayvan sahibine gösterilecek.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    private async Task<int?> HekimIdAsync() =>
        (await veterinerServisi.KullaniciyaGoreGetirAsync(userManager.GetUserId(User)!))?.Id;
}
