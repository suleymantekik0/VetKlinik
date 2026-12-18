using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Tüm kliniklerin randevuları: filtreleme, onaylama, reddetme ve klinik adına iptal.</summary>
public class RandevularController(IRandevuServisi randevuServisi, IVeterinerServisi veterinerServisi) : YonetimController
{
    /// <summary>?durum=Bekliyor&amp;veterinerId=1&amp;baslangic=2026-12-01&amp;bitis=2026-12-31&amp;arama=pamuk</summary>
    public async Task<IActionResult> Index(RandevuDurumu? durum, int? veterinerId, DateOnly? baslangic, DateOnly? bitis, string? arama)
    {
        // Filtresiz ilk açılışta geçmiş kayıtlarla boğulmamak için bugünden itibaren listelenir
        if (Request.Query.Count == 0)
            baslangic = DateOnly.FromDateTime(DateTime.Today);

        var model = new RandevuListeViewModel
        {
            Durum = durum, VeterinerId = veterinerId, Baslangic = baslangic, Bitis = bitis, Arama = arama,
            BekleyenSayisi = await randevuServisi.BekleyenSayisiAsync(),
            Hekimler = (await veterinerServisi.ListeleAsync(new VeterinerFiltresi()))
                .Select(v => new SelectListItem(v.TamAd, v.Id.ToString(), v.Id == veterinerId))
                .ToList(),
            Tablo = new RandevuTablosuModel
            {
                Randevular = await randevuServisi.ListeleAsync(new RandevuFiltresi(durum, veterinerId, baslangic, bitis, arama)),
                Area = "Yonetim",
                Controller = "Randevular",
                HekimSutunu = true,
                SilmeIslemi = true,
                BosMesaj = "Filtreye uyan randevu bulunamadı.",
                DonusUrl = Request.Path + Request.QueryString
            }
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donusUrl)
    {
        var sonuc = await randevuServisi.OnaylaAsync(id);
        if (sonuc.Basarili) Bilgi("Randevu onaylandı.");
        else Hata(sonuc.Hata!);
        return Don(donusUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden, string? donusUrl)
    {
        var sonuc = await randevuServisi.ReddetAsync(id, neden ?? string.Empty);
        if (sonuc.Basarili) Bilgi("Randevu reddedildi / iptal edildi; neden hayvan sahibine gösterilecek.");
        else Hata(sonuc.Hata!);
        return Don(donusUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, string? donusUrl)
    {
        var sonuc = await randevuServisi.SilAsync(id);
        if (sonuc.Basarili) Bilgi("Randevu kaydı silindi.");
        else Hata(sonuc.Hata!);
        return Don(donusUrl);
    }

    /// <summary>Filtreli listeye geri döner. Yalnızca site içi adres kabul edilir (açık yönlendirme önlenir).</summary>
    private IActionResult Don(string? donusUrl) =>
        Url.IsLocalUrl(donusUrl) ? LocalRedirect(donusUrl) : RedirectToAction(nameof(Index));
}
