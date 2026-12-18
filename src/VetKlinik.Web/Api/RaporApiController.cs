using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

/// <summary>Yönetim raporları (Admin).</summary>
[Route("api/raporlar")]
[Tags("Raporlar (Admin)")]
[Authorize(Roles = Roller.Admin)]
public class RaporApiController(IRandevuServisi randevuServisi) : ApiControllerTabani
{
    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro. Ciroya yalnızca tamamlanan randevular girer;
    /// tarih aralığı verilmezse tüm randevular hesaba katılır. Ör. ?baslangic=2026-12-01&amp;bitis=2026-12-31
    /// </summary>
    [HttpGet("hizmetler")]
    [ProducesResponseType<List<HizmetRaporOgesi>>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    public async Task<ActionResult<List<HizmetRaporOgesi>>> Hizmetler(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis)
            return Problem("Başlangıç tarihi bitiş tarihinden sonra olamaz.", statusCode: 400, title: "Geçersiz tarih aralığı");
        return await randevuServisi.HizmetRaporuAsync(baslangic, bitis);
    }
}
