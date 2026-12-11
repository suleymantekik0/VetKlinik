using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Veteriner hekim yönetimi: CRUD, uzmanlık/hizmet eşleştirme ve haftalık müsaitlik.</summary>
public class VeterinerlerController(
    IVeterinerServisi veterinerServisi,
    IKlinikServisi klinikServisi,
    IHizmetServisi hizmetServisi,
    IUzmanlikServisi uzmanlikServisi) : YonetimController
{
    /// <summary>Filtrelenebilir liste: ?klinikId=1&amp;uzmanlikId=2&amp;arama=ayşe&amp;durum=aktif</summary>
    public async Task<IActionResult> Index(int? klinikId, int? uzmanlikId, string? arama, string? durum)
    {
        bool? aktif = durum switch { "aktif" => true, "pasif" => false, _ => null };
        var model = new VeterinerListeViewModel
        {
            KlinikId = klinikId,
            UzmanlikId = uzmanlikId,
            Arama = arama,
            Durum = aktif is null ? null : durum,
            Veterinerler = await veterinerServisi.ListeleAsync(new VeterinerFiltresi(klinikId, uzmanlikId, arama, aktif)),
            Klinikler = KlinikSecenekleri(await klinikServisi.ListeleAsync(), klinikId, sadeceAktif: false),
            Uzmanliklar = (await uzmanlikServisi.ListeleAsync())
                .Select(u => new SelectListItem(u.Ad, u.Id.ToString(), u.Id == uzmanlikId)).ToList()
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    public async Task<IActionResult> Create()
    {
        var model = new VeterinerEklemeModel();
        await SecenekleriDoldurAsync(model, sadeceAktif: true);
        if (model.Klinikler.Count == 1)
            model.KlinikId = int.Parse(model.Klinikler[0].Value);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerEklemeModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await veterinerServisi.EkleAsync(model.GirdiyeDonustur(), model.Email, model.Sifre);
            if (sonuc.Basarili)
            {
                Bilgi($"{model.Ad} {model.Soyad} eklendi ve {model.Email.Trim()} hesabı oluşturuldu. Şimdi müsaitlik saatlerini girin.");
                return RedirectToAction(nameof(Musaitlik), new { id = sonuc.Deger });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        await SecenekleriDoldurAsync(model, sadeceAktif: true);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        if (veteriner is null) return NotFound();

        var model = VeterinerFormModel.EntitydenOlustur<VeterinerFormModel>(veteriner);
        await SecenekleriDoldurAsync(model, sadeceAktif: false);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinerFormModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await veterinerServisi.GuncelleAsync(model.GirdiyeDonustur());
            if (sonuc.Basarili)
            {
                Bilgi($"{model.Ad} {model.Soyad} bilgileri güncellendi.");
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.HesapEmail = (await veterinerServisi.GetirAsync(id))?.Kullanici?.Email;
        await SecenekleriDoldurAsync(model, sadeceAktif: false);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await veterinerServisi.SilAsync(id);
        if (sonuc.Basarili) Bilgi("Hekim ve giriş hesabı silindi.");
        else Hata(sonuc.Hata!);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Musaitlik(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        if (veteriner is null) return NotFound();

        var model = MusaitlikFormModel.EntitydenOlustur(veteriner);
        await KlinikSaatleriniDoldurAsync(model, veteriner.KlinikId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Musaitlik([FromRoute] int id, MusaitlikFormModel model)
    {
        if (id != model.VeterinerId) return BadRequest();

        var veteriner = await veterinerServisi.GetirAsync(id);
        if (veteriner is null) return NotFound();
        model.VeterinerAd = veteriner.TamAd;

        if (ModelState.IsValid)
        {
            var sonuc = await veterinerServisi.MusaitlikleriKaydetAsync(id, model.GirdilereDonustur());
            if (sonuc.Basarili)
            {
                Bilgi($"{veteriner.TamAd} müsaitlik saatleri kaydedildi.");
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        await KlinikSaatleriniDoldurAsync(model, veteriner.KlinikId);
        return View(model);
    }

    private async Task SecenekleriDoldurAsync(VeterinerFormModel model, bool sadeceAktif)
    {
        model.Klinikler = KlinikSecenekleri(await klinikServisi.ListeleAsync(), model.KlinikId, sadeceAktif);
        model.TumUzmanliklar = await uzmanlikServisi.ListeleAsync();
        model.TumHizmetler = await hizmetServisi.ListeleAsync(new HizmetFiltresi());
    }

    private async Task KlinikSaatleriniDoldurAsync(MusaitlikFormModel model, int klinikId)
    {
        var klinik = await klinikServisi.GetirAsync(klinikId, calismaSaatleriyle: true);
        model.KlinikSaatleri = klinik?.CalismaSaatleri.OrderBy(c => ((int)c.Gun + 6) % 7).ToList() ?? [];
    }
}
