using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Klinik tanımları (CRUD) ve haftalık çalışma saatleri.</summary>
public class KliniklerController(IKlinikServisi klinikServisi) : YonetimController
{
    public async Task<IActionResult> Index() => View(await klinikServisi.ListeleAsync());

    public async Task<IActionResult> Details(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id, calismaSaatleriyle: true);
        return klinik is null ? NotFound() : View(klinik);
    }

    public IActionResult Create() => View(new KlinikFormModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KlinikFormModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await klinikServisi.EkleAsync(model.EntityeDonustur());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        Bilgi($"\"{model.Ad.Trim()}\" kliniği eklendi. Varsayılan çalışma saatlerini kontrol edin.");
        return RedirectToAction(nameof(CalismaSaatleri), new { id = sonuc.Deger });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id);
        return klinik is null ? NotFound() : View(KlinikFormModel.EntitydenOlustur(klinik));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, KlinikFormModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var sonuc = await klinikServisi.GuncelleAsync(model.EntityeDonustur());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        Bilgi("Klinik bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await klinikServisi.SilAsync(id);
        if (sonuc.Basarili) Bilgi("Klinik silindi.");
        else Hata(sonuc.Hata!);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CalismaSaatleri(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id, calismaSaatleriyle: true);
        return klinik is null ? NotFound() : View(CalismaSaatleriFormModel.EntitydenOlustur(klinik));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatleri([FromRoute] int id, CalismaSaatleriFormModel model)
    {
        if (id != model.KlinikId) return BadRequest();

        var klinik = await klinikServisi.GetirAsync(id);
        if (klinik is null) return NotFound();
        model.KlinikAd = klinik.Ad;

        // Formdan 7 günün tamamı gelmeli (gizli Gun alanları)
        var beklenen = CalismaSaatleriFormModel.HaftaPazartesidenBaslar().ToHashSet();
        if (model.Gunler.Count != 7 || !model.Gunler.Select(g => g.Gun).ToHashSet().SetEquals(beklenen))
            return BadRequest();

        if (!ModelState.IsValid) return View(model);

        var sonuc = await klinikServisi.CalismaSaatleriniKaydetAsync(id, model.GirdilereDonustur());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        Bilgi($"{klinik.Ad} çalışma saatleri kaydedildi.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
