using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

/// <summary>Türkçe giriş sayfası (hazır Identity sayfasının yerine geçer).</summary>
[AllowAnonymous]
public class LoginModel(SignInManager<ApplicationUser> signInManager, ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool BeniHatirla { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        // Önceki dış oturum çerezini temizle
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        ReturnUrl = returnUrl ?? Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return Page();

        var sonuc = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Sifre, Input.BeniHatirla, lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            logger.LogInformation("Giriş yapıldı: {Email}", Input.Email);
            return LocalRedirect(returnUrl);
        }

        ModelState.AddModelError(string.Empty, sonuc.IsLockedOut
            ? "Hesabınız geçici olarak kilitlendi. Lütfen daha sonra tekrar deneyin."
            : "E-posta veya şifre hatalı.");
        return Page();
    }
}
