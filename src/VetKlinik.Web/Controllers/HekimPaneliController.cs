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
    IMuayeneServisi muayeneServisi,
    UserManager<ApplicationUser> userManager) : Controller
{
    private const int YaklasanGunSayisi = 14;
    private const int TamamlananGunSayisi = 30;

    public async Task<IActionResult> Index()
    {
        var hekim = await veterinerServisi.KullaniciyaGoreGetirAsync(userManager.GetUserId(User)!);
        if (hekim is null)
            return View("HesapBagliDegil");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var donus = Url.Action(nameof(Index));

        RandevuTablosuModel Tablo(List<RandevuYonetimOgesi> liste, string bosMesaj) => new()
        {
            Randevular = liste, Area = "", Controller = "HekimPaneli", BosMesaj = bosMesaj, DonusUrl = donus,
            MuayeneIslemi = true
        };

        var bekleyenler = (await randevuServisi.ListeleAsync(new RandevuFiltresi(RandevuDurumu.Bekliyor, hekim.Id, bugun)))
            .Where(r => r.KararBekliyor).ToList();
        var bugunku = await randevuServisi.ListeleAsync(new RandevuFiltresi(null, hekim.Id, bugun, bugun));
        var yaklasan = await randevuServisi.ListeleAsync(
            new RandevuFiltresi(RandevuDurumu.Onaylandi, hekim.Id, bugun.AddDays(1), bugun.AddDays(YaklasanGunSayisi)));

        var notBekleyenler = (await randevuServisi.ListeleAsync(new RandevuFiltresi(RandevuDurumu.Onaylandi, hekim.Id, null, bugun)))
            .Where(r => r.MuayeneBekliyor).ToList();
        var tamamlananlar = await randevuServisi.ListeleAsync(
            new RandevuFiltresi(RandevuDurumu.Tamamlandi, hekim.Id, bugun.AddDays(-TamamlananGunSayisi), bugun));
        tamamlananlar.Reverse(); // en yeni muayene üstte

        return View(new HekimPaneliViewModel
        {
            Hekim = hekim,
            YaklasanGunSayisi = YaklasanGunSayisi,
            Bekleyenler = Tablo(bekleyenler, "Onay bekleyen randevu talebi yok."),
            NotBekleyenler = Tablo(notBekleyenler, "Muayene notu bekleyen randevu yok."),
            TamamlananGunSayisi = TamamlananGunSayisi,
            Tamamlananlar = Tablo(tamamlananlar, $"Son {TamamlananGunSayisi} günde tamamlanan randevu yok."),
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

    /// <summary>Muayene formu: saati gelmiş onaylı randevuda yeni not, tamamlanmış randevuda düzenleme.</summary>
    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await HekimRandevusuAsync(id);
        if (randevu is null) return NotFound();

        var girilebilir = randevu.Durum == RandevuDurumu.Tamamlandi
            || (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= DateTime.Now);
        if (!girilebilir)
        {
            TempData["Hata"] = "Muayene notu yalnızca saati gelmiş onaylı randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }
        return View(await MuayeneSayfasiAsync(randevu, MuayeneFormModel.EntitydenOlustur(randevu.MuayeneNotu)));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, [Bind(Prefix = nameof(MuayeneSayfasiViewModel.Form))] MuayeneFormModel form)
    {
        var randevu = await HekimRandevusuAsync(id);
        if (randevu is null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await muayeneServisi.KaydetAsync(form.GirdiyeDonustur(id), randevu.VeterinerId);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = randevu.Durum == RandevuDurumu.Tamamlandi
                    ? "Muayene notu güncellendi."
                    : "Muayene notu kaydedildi, randevu tamamlandı.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(await MuayeneSayfasiAsync(randevu, form));
    }

    private async Task<Randevu?> HekimRandevusuAsync(int randevuId) =>
        await HekimIdAsync() is int hekimId ? await muayeneServisi.HekimRandevusuAsync(randevuId, hekimId) : null;

    private async Task<MuayeneSayfasiViewModel> MuayeneSayfasiAsync(Randevu randevu, MuayeneFormModel form) => new()
    {
        Randevu = randevu,
        Form = form,
        OncekiMuayeneler = (await muayeneServisi.HayvanGecmisiAsync(randevu.EvcilHayvanId))
            .Where(m => m.Id != randevu.Id).ToList()
    };

    private async Task<int?> HekimIdAsync() =>
        (await veterinerServisi.KullaniciyaGoreGetirAsync(userManager.GetUserId(User)!))?.Id;
}
