using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Kliniklerin sunduğu hizmetler (muayene, aşı, kısırlaştırma...) için CRUD.</summary>
public class HizmetlerController(IHizmetServisi hizmetServisi, IKlinikServisi klinikServisi) : YonetimController
{
    /// <summary>Filtrelenebilir liste: ?klinikId=1&amp;arama=aşı&amp;durum=aktif</summary>
    public async Task<IActionResult> Index(int? klinikId, string? arama, string? durum)
    {
        bool? aktif = durum switch { "aktif" => true, "pasif" => false, _ => null };
        var model = new HizmetListeViewModel
        {
            KlinikId = klinikId,
            Arama = arama,
            Durum = aktif is null ? null : durum,
            Hizmetler = await hizmetServisi.ListeleAsync(new HizmetFiltresi(klinikId, arama, aktif)),
            Klinikler = await KlinikSecenekleriAsync(klinikId, sadeceAktif: false)
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    public async Task<IActionResult> Create(int? klinikId)
    {
        var model = new HizmetFormModel { KlinikId = klinikId };
        model.Klinikler = await KlinikSecenekleriAsync(model.KlinikId);
        // Tek klinik varsa önceden seçili gelsin
        if (model.KlinikId is null && model.Klinikler.Count == 1)
            model.KlinikId = int.Parse(model.Klinikler[0].Value);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HizmetFormModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await hizmetServisi.EkleAsync(model.EntityeDonustur());
            if (sonuc.Basarili)
            {
                Bilgi($"\"{model.Ad.Trim()}\" hizmeti eklendi.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.Klinikler = await KlinikSecenekleriAsync(model.KlinikId);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        if (hizmet is null) return NotFound();

        var model = HizmetFormModel.EntitydenOlustur(hizmet);
        model.Klinikler = await KlinikSecenekleriAsync(model.KlinikId, sadeceAktif: false);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, HizmetFormModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await hizmetServisi.GuncelleAsync(model.EntityeDonustur());
            if (sonuc.Basarili)
            {
                Bilgi($"\"{model.Ad.Trim()}\" hizmeti güncellendi.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.Klinikler = await KlinikSecenekleriAsync(model.KlinikId, sadeceAktif: false);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await hizmetServisi.SilAsync(id);
        if (sonuc.Basarili) Bilgi("Hizmet silindi.");
        else Hata(sonuc.Hata!);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Klinik açılır listesi. Yeni kayıtta yalnızca aktif klinikler sunulur;
    /// düzenleme ve filtrede pasif klinikler de "(pasif)" etiketiyle görünür.
    /// </summary>
    private async Task<List<SelectListItem>> KlinikSecenekleriAsync(int? seciliId, bool sadeceAktif = true)
    {
        var klinikler = await klinikServisi.ListeleAsync();
        return klinikler
            .Where(k => !sadeceAktif || k.Aktif || k.Id == seciliId)
            .Select(k => new SelectListItem(k.Aktif ? k.Ad : $"{k.Ad} (pasif)", k.Id.ToString(), k.Id == seciliId))
            .ToList();
    }
}
