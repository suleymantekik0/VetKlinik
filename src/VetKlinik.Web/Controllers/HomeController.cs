using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.ViewModels;

namespace VetKlinik.Web.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    /// <summary>Herkese açık ana sayfa: klinik bilgisi, çalışma saatleri, hizmetler ve hekimler.</summary>
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await db.Klinikler
                .AsNoTracking()
                .Include(k => k.CalismaSaatleri)
                .FirstOrDefaultAsync(k => k.Aktif),

            Hizmetler = await db.Hizmetler
                .AsNoTracking()
                .Where(h => h.Aktif)
                .OrderBy(h => h.Ad)
                .ToListAsync(),

            Veterinerler = await db.Veterinerler
                .AsNoTracking()
                .Where(v => v.Aktif)
                .Include(v => v.Uzmanliklar)
                .OrderBy(v => v.Ad)
                .ToListAsync()
        };
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        // API istemcisine HTML yerine ProblemDetails dönülür
        if (HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path.StartsWith("/api/") == true)
            return Problem(title: "Beklenmeyen bir hata oluştu", statusCode: 500);
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    /// <summary>404 gibi gövdesiz hata yanıtlarının sayfası (durum kodu korunur).</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult DurumKodu(int id) => View("Error", id == 404
        ? new ErrorViewModel { Baslik = "Sayfa bulunamadı", Mesaj = "Aradığınız sayfa veya kayıt yok ya da kaldırılmış olabilir." }
        : new ErrorViewModel { Baslik = $"İstek tamamlanamadı ({id})", Mesaj = "Sayfayı yenileyip tekrar deneyin." });
}
