using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

/// <summary>Çıkış yalnızca menüdeki formdan POST ile yapılır (bağlantıya tıklatarak oturum kapattırılamaz).</summary>
public class LogoutModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    public IActionResult OnGet() => LocalRedirect("~/");

    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        TempData["Bilgi"] = "Çıkış yapıldı.";
        return LocalRedirect("~/");
    }
}
