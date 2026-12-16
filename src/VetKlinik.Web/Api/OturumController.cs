using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Api;

[Route("api/oturum")]
[Tags("Oturum")]
public class OturumController(SignInManager<ApplicationUser> signInManager) : ApiControllerTabani
{
    /// <summary>E-posta ve şifreyle erişim anahtarı (Bearer token) alır; 1 saat geçerlidir.</summary>
    [HttpPost, AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(200)]
    [ProducesResponseType<ProblemDetails>(401)]
    public async Task<IActionResult> Ac(OturumIstegi istek)
    {
        // Çerez yerine token üretilsin; başarılı girişte yanıtı Bearer işleyicisi yazar
        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        var sonuc = await signInManager.PasswordSignInAsync(
            istek.Email!, istek.Sifre!, isPersistent: false, lockoutOnFailure: true);

        if (sonuc.Succeeded) return new EmptyResult();
        return Problem(
            sonuc.IsLockedOut ? "Hesap geçici olarak kilitlendi, daha sonra tekrar deneyin." : "E-posta veya şifre hatalı.",
            statusCode: 401, title: "Giriş başarısız");
    }
}
