using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Web.Api;

/// <summary>
/// REST API controller'larının tabanı. Yalnızca Bearer token kabul edilir; site çerezi geçerli değildir
/// (tarayıcıdaki oturum üzerinden sahte istek gönderilemez). Herkese açık uçlar [AllowAnonymous] ile işaretlenir.
/// Durum kodları: 400 geçersiz veri, 401 token yok, 403 rol yetersiz, 404 kayıt yok, 409 iş kuralı ihlali.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = TokenSemasi)]
[Produces("application/json")]
public abstract class ApiControllerTabani : ControllerBase
{
    /// <summary>IdentityConstants.BearerScheme ile aynı değer (öznitelikte sabit gerektiği için burada).</summary>
    private const string TokenSemasi = "Identity.Bearer";

    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected ObjectResult Bulunamadi(string mesaj) => Problem(mesaj, statusCode: 404, title: "Kayıt bulunamadı");

    protected ObjectResult KuralIhlali(string? mesaj) => Problem(mesaj, statusCode: 409, title: "İşlem yapılamadı");
}
