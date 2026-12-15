using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Üyenin randevu alması, randevularını görmesi ve iptal etmesi.</summary>
[Authorize(Roles = Roller.Uye)]
public class RandevularController(
    IRandevuServisi randevuServisi,
    IEvcilHayvanServisi hayvanServisi,
    IMuayeneServisi muayeneServisi,
    UserManager<ApplicationUser> userManager) : Controller
{
    private string KullaniciId => userManager.GetUserId(User)!;

    public async Task<IActionResult> Index() =>
        View(await randevuServisi.UyeRandevulariAsync(KullaniciId));

    /// <summary>Randevu formu. ?hayvanId= ve ?hizmetId= ile önceden seçili gelebilir.</summary>
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId)
    {
        var model = new RandevuFormModel { EvcilHayvanId = hayvanId, HizmetId = hizmetId };
        await SecenekleriDoldurAsync(model);

        if (model.Hayvanlar.Count == 0)
        {
            TempData["Bilgi"] = "Randevu alabilmek için önce evcil hayvanınızı eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvanlar");
        }
        if (model.Hayvanlar.Count == 1)
            model.EvcilHayvanId = int.Parse(model.Hayvanlar[0].Value);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuFormModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await randevuServisi.OlusturAsync(model.GirdiyeDonustur(), KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"Randevu talebiniz alındı ({model.Tarih:dd.MM.yyyy} {model.Saat:HH\\:mm}). " +
                                    "Klinik onayladığında durumu bu sayfada görebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            // Saat artık uygun değilse seçim kaldırılır; kullanıcı güncel listeden yeniden seçer
            ModelState.Remove(nameof(model.Saat));
            model.Saat = null;
        }
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevuServisi.UyeIptalEtAsync(id, KullaniciId);
        if (sonuc.Basarili) TempData["Bilgi"] = "Randevunuz iptal edildi.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Tamamlanan randevunun muayene notu (yalnızca hayvanın sahibi görebilir).</summary>
    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await muayeneServisi.UyeMuayenesiAsync(id, KullaniciId);
        return randevu is null ? NotFound() : View(randevu);
    }

    // ---- Formun JavaScript ile çağırdığı JSON uçları ----

    /// <summary>Seçilen hizmeti verebilen hekimler.</summary>
    [HttpGet]
    public async Task<IActionResult> Hekimler(int hizmetId) =>
        Json(await randevuServisi.HekimSecenekleriAsync(hizmetId));

    /// <summary>Hekimin seçilen gündeki boş saatleri: { saatler: ["09:00", ...], mesaj: null }</summary>
    [HttpGet]
    public async Task<IActionResult> Saatler(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var sonuc = await randevuServisi.BosSaatleriGetirAsync(veterinerId, hizmetId, tarih);
        if (!sonuc.Basarili)
            return Json(new { saatler = Array.Empty<string>(), mesaj = sonuc.Hata });

        var saatler = sonuc.Deger!.Select(s => s.ToString("HH:mm")).ToList();
        return Json(new { saatler, mesaj = saatler.Count == 0 ? "Bu gün için boş saat kalmadı." : null });
    }

    private async Task SecenekleriDoldurAsync(RandevuFormModel model)
    {
        model.Hayvanlar = (await hayvanServisi.ListeleAsync(KullaniciId))
            .Select(h => new SelectListItem($"{h.Ad} ({h.Irk})", h.Id.ToString(), h.Id == model.EvcilHayvanId))
            .ToList();
        model.Hizmetler = await randevuServisi.HizmetSecenekleriAsync();
    }
}
