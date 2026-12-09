using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

/// <summary>
/// Hayvan sahiplerinin üye olduğu sayfa. Hazır Identity sayfasının yerine geçer;
/// Ad/Soyad alanlarını ekler ve yeni hesaba otomatik olarak "Uye" rolünü verir.
/// </summary>
[AllowAnonymous]
public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Şifre (tekrar)")]
        [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string SifreTekrar { get; set; } = string.Empty;
    }

    public IActionResult OnGet(string? returnUrl = null)
    {
        // Zaten giriş yapmış kullanıcının tekrar üye olmasına gerek yok
        if (signInManager.IsSignedIn(User))
            return LocalRedirect(Url.Content("~/"));

        ReturnUrl = returnUrl;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return Page();

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            Ad = Input.Ad.Trim(),
            Soyad = Input.Soyad.Trim(),
            PhoneNumber = Input.Telefon,
            KayitTarihi = DateTime.Now
        };

        var sonuc = await userManager.CreateAsync(user, Input.Sifre);
        if (sonuc.Succeeded)
        {
            // Kayıt sayfasından gelen herkes hayvan sahibidir: "Uye" rolü otomatik verilir.
            // Admin ve Veteriner hesapları yalnızca admin tarafından oluşturulur.
            await userManager.AddToRoleAsync(user, Roller.Uye);
            logger.LogInformation("Yeni üye kaydı: {Email}", user.Email);

            await signInManager.SignInAsync(user, isPersistent: false);
            TempData["Bilgi"] = $"Hoş geldiniz {user.Ad}, üyeliğiniz oluşturuldu.";
            return LocalRedirect(returnUrl);
        }

        // DuplicateUserName ve DuplicateEmail aynı mesaja dönüştüğü için tekrarları ayıkla
        foreach (var mesaj in sonuc.Errors.Select(HataMesaji).Distinct())
            ModelState.AddModelError(string.Empty, mesaj);

        return Page();
    }

    /// <summary>Identity'nin İngilizce hata mesajlarından sık görülenleri Türkçeleştirir.</summary>
    private static string HataMesaji(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle kayıtlı bir hesap zaten var.",
        "InvalidEmail" => "E-posta adresi geçersiz.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => hata.Description
    };
}
