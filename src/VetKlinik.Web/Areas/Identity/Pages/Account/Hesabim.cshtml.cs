using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

/// <summary>Giriş yapan kullanıcının profil bilgileri ve şifre değişikliği.</summary>
[Authorize]
public class HesabimModel(
    UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) : PageModel
{
    public string Email { get; private set; } = string.Empty;
    public ProfilFormu Profil { get; private set; } = new();
    public SifreFormu Sifre { get; private set; } = new();

    /// <summary>Hekimin adı ve telefonu hekim kaydının parçasıdır; yalnızca yönetici değiştirir.</summary>
    public bool ProfilDuzenlenebilir => !User.IsInRole(Roller.Veteriner);

    public class ProfilFormu
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
        public string Soyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
        [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
        public string? Telefon { get; set; }
    }

    public class SifreFormu
    {
        [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string Mevcut { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string Yeni { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre (tekrar)")]
        [Compare(nameof(Yeni), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string YeniTekrar { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();
        Doldur(kullanici);
        return Page();
    }

    // Formlar ayrı parametrelerle bağlanır: biri gönderilirken diğerinin zorunlu alanları hata vermez

    public async Task<IActionResult> OnPostProfilAsync([Bind(Prefix = nameof(Profil))] ProfilFormu profil)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();
        if (!ProfilDuzenlenebilir) return Forbid();

        if (ModelState.IsValid)
        {
            kullanici.Ad = profil.Ad.Trim();
            kullanici.Soyad = profil.Soyad.Trim();
            kullanici.PhoneNumber = string.IsNullOrWhiteSpace(profil.Telefon) ? null : profil.Telefon.Trim();
            var sonuc = await userManager.UpdateAsync(kullanici);
            if (sonuc.Succeeded)
            {
                TempData["Bilgi"] = "Bilgileriniz güncellendi.";
                return RedirectToPage();
            }
            HatalariEkle(sonuc);
        }
        Doldur(kullanici);
        Profil = profil;
        return Page();
    }

    public async Task<IActionResult> OnPostSifreAsync([Bind(Prefix = nameof(Sifre))] SifreFormu sifre)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        if (ModelState.IsValid)
        {
            var sonuc = await userManager.ChangePasswordAsync(kullanici, sifre.Mevcut, sifre.Yeni);
            if (sonuc.Succeeded)
            {
                await signInManager.RefreshSignInAsync(kullanici); // bu oturum açık kalsın
                TempData["Bilgi"] = "Şifreniz değiştirildi.";
                return RedirectToPage();
            }
            HatalariEkle(sonuc);
        }
        Doldur(kullanici);
        return Page();
    }

    private void Doldur(ApplicationUser k)
    {
        Email = k.Email ?? string.Empty;
        Profil = new ProfilFormu { Ad = k.Ad, Soyad = k.Soyad, Telefon = k.PhoneNumber };
    }

    private void HatalariEkle(IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError(string.Empty, hata.Description);
    }
}
