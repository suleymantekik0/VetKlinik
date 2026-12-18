using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Üyenin kendi evcil hayvanları ve aşı geçmişi. Sahiplik kontrolü servis katmanında yapılır:
/// başka bir üyenin hayvanının Id'si adres çubuğuna yazılsa bile 404 döner.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController(
    IEvcilHayvanServisi hayvanServisi,
    IMuayeneServisi muayeneServisi,
    UserManager<ApplicationUser> userManager) : Controller
{
    // Fotoğraf sınırı 2 MB; form alanlarıyla birlikte istek biraz daha büyük olabilir
    private const long IstekSiniri = 3 * 1024 * 1024;

    private string KullaniciId => userManager.GetUserId(User)!;

    public async Task<IActionResult> Index() =>
        View(await hayvanServisi.ListeleAsync(KullaniciId));

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await hayvanServisi.GetirAsync(id, KullaniciId);
        if (hayvan is null) return NotFound();

        return View(new EvcilHayvanDetayViewModel
        {
            Hayvan = hayvan,
            Muayeneler = await muayeneServisi.HayvanGecmisiAsync(id),
            YeniAsi = new AsiFormModel
            {
                EvcilHayvanId = id,
                YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
            }
        });
    }

    public IActionResult Create() => View(new EvcilHayvanFormModel());

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(IstekSiniri)]
    public async Task<IActionResult> Create(EvcilHayvanFormModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await hayvanServisi.EkleAsync(model.EntityeDonustur(KullaniciId), model.Fotograf);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"{model.Ad.Trim()} kaydedildi. Aşı geçmişini bu sayfadan ekleyebilirsiniz.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Deger });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await hayvanServisi.GetirAsync(id, KullaniciId);
        return hayvan is null ? NotFound() : View(EvcilHayvanFormModel.EntitydenOlustur(hayvan));
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(IstekSiniri)]
    public async Task<IActionResult> Edit([FromRoute] int id, EvcilHayvanFormModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await hayvanServisi.GuncelleAsync(
                model.EntityeDonustur(KullaniciId), model.Fotograf, model.FotografiKaldir);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"{model.Ad.Trim()} bilgileri güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        // Mevcut fotoğraf yolu formdan değil veritabanından gösterilir
        model.MevcutFotografYolu = (await hayvanServisi.GetirAsync(id, KullaniciId))?.FotografYolu;
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await hayvanServisi.GetirAsync(id, KullaniciId);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await hayvanServisi.SilAsync(id, KullaniciId);
        if (sonuc.Basarili)
        {
            TempData["Bilgi"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle([Bind(Prefix = nameof(EvcilHayvanDetayViewModel.YeniAsi))] AsiFormModel model)
    {
        var hayvan = await hayvanServisi.GetirAsync(model.EvcilHayvanId, KullaniciId);
        if (hayvan is null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await hayvanServisi.AsiEkleAsync(model.EntityeDonustur(), KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"{model.AsiAdi.Trim()} aşısı eklendi.";
                return RedirectToAction(nameof(Details), null, new { id = model.EvcilHayvanId }, "asilar");
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        // Hatalı formu, girilen değerler korunarak detay sayfasında yeniden göster
        return View(nameof(Details), new EvcilHayvanDetayViewModel
        {
            Hayvan = hayvan,
            YeniAsi = model,
            Muayeneler = await muayeneServisi.HayvanGecmisiAsync(hayvan.Id)
        });
    }

    /// <summary>Sahibin girdiği aşı kaydını düzenleme (hekimin girdiği kayıt değiştirilemez).</summary>
    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var asi = await hayvanServisi.AsiGetirAsync(id, KullaniciId);
        if (asi is null) return NotFound();
        if (asi.VeterinerId is not null)
        {
            TempData["Hata"] = "Hekim tarafından girilen aşı kaydı değiştirilemez.";
            return RedirectToAction(nameof(Details), null, new { id = asi.EvcilHayvanId }, "asilar");
        }
        ViewData["Hayvan"] = asi.EvcilHayvan;
        return View(new AsiFormModel
        {
            Id = asi.Id, EvcilHayvanId = asi.EvcilHayvanId, AsiAdi = asi.AsiAdi,
            YapilmaTarihi = asi.YapilmaTarihi, SonrakiDozTarihi = asi.SonrakiDozTarihi, Notlar = asi.Notlar
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle([FromRoute] int id, AsiFormModel model)
    {
        var asi = await hayvanServisi.AsiGetirAsync(id, KullaniciId);
        if (asi is null) return NotFound();
        model.Id = id;
        model.EvcilHayvanId = asi.EvcilHayvanId; // formdan gelen değere güvenilmez

        if (ModelState.IsValid)
        {
            var sonuc = await hayvanServisi.AsiGuncelleAsync(model.EntityeDonustur(), KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"{model.AsiAdi.Trim()} aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Details), null, new { id = asi.EvcilHayvanId }, "asilar");
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        ViewData["Hayvan"] = asi.EvcilHayvan;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id, int hayvanId)
    {
        var sonuc = await hayvanServisi.AsiSilAsync(id, KullaniciId);
        if (sonuc.Basarili) TempData["Bilgi"] = "Aşı kaydı silindi.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), null, new { id = hayvanId }, "asilar");
    }
}
