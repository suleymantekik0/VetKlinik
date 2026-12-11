using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Hekim uzmanlık alanları (küçük hayvan, egzotik, cerrahi...) için CRUD.</summary>
public class UzmanliklarController(IUzmanlikServisi uzmanlikServisi) : YonetimController
{
    /// <summary>Liste ve üstte yeni uzmanlık ekleme formu tek sayfada.</summary>
    public async Task<IActionResult> Index() =>
        View(new UzmanlikListeViewModel { Uzmanliklar = await uzmanlikServisi.ListeleAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Yeni")] UzmanlikFormModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await uzmanlikServisi.EkleAsync(model.Ad);
            if (sonuc.Basarili)
            {
                Bilgi($"\"{model.Ad.Trim()}\" uzmanlık alanı eklendi.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(nameof(Index), new UzmanlikListeViewModel
        {
            Uzmanliklar = await uzmanlikServisi.ListeleAsync(),
            Yeni = model
        });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await uzmanlikServisi.GetirAsync(id);
        return uzmanlik is null ? NotFound() : View(new UzmanlikFormModel { Id = uzmanlik.Id, Ad = uzmanlik.Ad });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, UzmanlikFormModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await uzmanlikServisi.GuncelleAsync(id, model.Ad);
            if (sonuc.Basarili)
            {
                Bilgi("Uzmanlık alanı güncellendi.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var liste = await uzmanlikServisi.ListeleAsync();
        var uzmanlik = liste.FirstOrDefault(u => u.Id == id);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await uzmanlikServisi.SilAsync(id);
        if (sonuc.Basarili) Bilgi("Uzmanlık alanı silindi.");
        else Hata(sonuc.Hata!);
        return RedirectToAction(nameof(Index));
    }
}
