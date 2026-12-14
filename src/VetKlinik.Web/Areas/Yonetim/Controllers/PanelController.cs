using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Areas.Yonetim.Models;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Areas.Yonetim.Controllers;

/// <summary>Yönetim panelinin giriş sayfası: sistemdeki kayıtların özet sayıları.</summary>
public class PanelController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var model = new PanelOzetiViewModel
        {
            KlinikSayisi = await db.Klinikler.CountAsync(),
            AktifHizmetSayisi = await db.Hizmetler.CountAsync(h => h.Aktif),
            PasifHizmetSayisi = await db.Hizmetler.CountAsync(h => !h.Aktif),
            VeterinerSayisi = await db.Veterinerler.CountAsync(v => v.Aktif),
            UyeSayisi = (await userManager.GetUsersInRoleAsync(Roller.Uye)).Count,
            EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            // Saati geçmiş talepler artık karar beklemez; Randevular sayfasındaki rozetle aynı sayı
            BekleyenRandevuSayisi = await db.Randevular.CountAsync(r =>
                r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > DateTime.Now),
            BugunkuRandevuSayisi = await db.Randevular.CountAsync(r =>
                r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1))
        };
        return View(model);
    }
}
