using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[Route("api/klinikler")]
[Tags("Klinikler")]
[AllowAnonymous]
public class KliniklerApiController(IKlinikServisi klinikServisi) : ApiControllerTabani
{
    /// <summary>Aktif klinikler.</summary>
    [HttpGet]
    public async Task<List<KlinikDto>> Listele() =>
        (await klinikServisi.ListeleAsync()).Where(k => k.Aktif)
            .Select(k => new KlinikDto(k.Id, k.Ad, k.Adres, k.Telefon)).ToList();

    /// <summary>Klinik bilgisi ve haftalık çalışma saatleri.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<KlinikDetayDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<KlinikDetayDto>> Getir(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id, calismaSaatleriyle: true);
        return klinik is { Aktif: true } ? KlinikDetayDto.Olustur(klinik) : Bulunamadi("Klinik bulunamadı.");
    }
}

[Route("api/hizmetler")]
[Tags("Hizmetler")]
public class HizmetlerApiController(IHizmetServisi hizmetServisi, IRandevuServisi randevuServisi) : ApiControllerTabani
{
    /// <summary>Belirli bir günde bu hizmeti verebilecek, boş saati olan hekimler ve boş saatleri.</summary>
    [HttpGet("{id:int}/uygun-hekimler"), AllowAnonymous]
    [ProducesResponseType<UygunHekimlerDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<UygunHekimlerDto>> UygunHekimler(
        int id, [Required(ErrorMessage = "tarih zorunludur (yyyy-AA-gg).")] DateOnly? tarih)
    {
        if (await hizmetServisi.GetirAsync(id) is not { Aktif: true }) return Bulunamadi("Hizmet bulunamadı.");
        return UygunHekimlerDto.Olustur(id, tarih!.Value, await randevuServisi.UygunHekimlerAsync(id, tarih.Value));
    }

    /// <summary>Aktif hizmetler; klinik ve metne göre filtrelenebilir.</summary>
    [HttpGet, AllowAnonymous]
    public async Task<List<HizmetDto>> Listele(int? klinikId, string? arama) =>
        (await hizmetServisi.ListeleAsync(new HizmetFiltresi(klinikId, arama, Aktif: true)))
            .Select(h => HizmetDto.Olustur(h)).ToList();

    /// <summary>Tek hizmet. Pasif hizmeti yalnızca yönetici görebilir.</summary>
    [HttpGet("{id:int}"), AllowAnonymous]
    [ProducesResponseType<HizmetDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        return hizmet is not null && (hizmet.Aktif || User.IsInRole(Roller.Admin))
            ? HizmetDto.Olustur(hizmet)
            : Bulunamadi("Hizmet bulunamadı.");
    }

    /// <summary>Yeni hizmet ekler (Admin).</summary>
    [HttpPost, Authorize(Roles = Roller.Admin)]
    [ProducesResponseType<HizmetDto>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<HizmetDto>> Ekle(HizmetIstegi istek)
    {
        var sonuc = await hizmetServisi.EkleAsync(istek.EntityeDonustur());
        if (!sonuc.Basarili) return KuralIhlali(sonuc.Hata);
        var hizmet = await hizmetServisi.GetirAsync(sonuc.Deger);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Deger }, HizmetDto.Olustur(hizmet!));
    }

    /// <summary>Hizmeti günceller (Admin).</summary>
    [HttpPut("{id:int}"), Authorize(Roles = Roller.Admin)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Guncelle(int id, HizmetIstegi istek)
    {
        if (await hizmetServisi.GetirAsync(id) is null) return Bulunamadi("Hizmet bulunamadı.");
        var sonuc = await hizmetServisi.GuncelleAsync(istek.EntityeDonustur(id));
        return sonuc.Basarili ? NoContent() : KuralIhlali(sonuc.Hata);
    }

    /// <summary>Hizmeti siler (Admin). Randevusu olan hizmet silinemez.</summary>
    [HttpDelete("{id:int}"), Authorize(Roles = Roller.Admin)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Sil(int id)
    {
        if (await hizmetServisi.GetirAsync(id) is null) return Bulunamadi("Hizmet bulunamadı.");
        var sonuc = await hizmetServisi.SilAsync(id);
        return sonuc.Basarili ? NoContent() : KuralIhlali(sonuc.Hata);
    }
}

[Route("api/hekimler")]
[Tags("Hekimler")]
[AllowAnonymous]
public class HekimlerApiController(IVeterinerServisi veterinerServisi, IRandevuServisi randevuServisi) : ApiControllerTabani
{
    /// <summary>Aktif hekimler; klinik, uzmanlık ve ada göre filtrelenebilir.</summary>
    [HttpGet]
    public async Task<List<HekimDto>> Listele(int? klinikId, int? uzmanlikId, string? arama) =>
        (await veterinerServisi.ListeleAsync(new VeterinerFiltresi(klinikId, uzmanlikId, arama, Aktif: true)))
            .Select(v => new HekimDto(v.Id, v.TamAd, v.Uzmanliklar)).ToList();

    /// <summary>Hekimin hizmetleri ve haftalık müsaitliği.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<HekimDetayDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<HekimDetayDto>> Getir(int id)
    {
        var hekim = await veterinerServisi.GetirAsync(id);
        return hekim is { Aktif: true } ? HekimDetayDto.Olustur(hekim) : Bulunamadi("Hekim bulunamadı.");
    }

    /// <summary>Hekimin verilen gün ve hizmet için boş randevu saatleri.</summary>
    [HttpGet("{id:int}/bos-saatler")]
    [ProducesResponseType<BosSaatlerDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<BosSaatlerDto>> BosSaatler(
        int id,
        [Required(ErrorMessage = "hizmetId zorunludur.")] int? hizmetId,
        [Required(ErrorMessage = "tarih zorunludur (yyyy-AA-gg).")] DateOnly? tarih)
    {
        if (await veterinerServisi.GetirAsync(id) is not { Aktif: true }) return Bulunamadi("Hekim bulunamadı.");
        return BosSaatlerDto.Olustur(tarih!.Value,
            await randevuServisi.BosSaatleriGetirAsync(id, hizmetId!.Value, tarih.Value));
    }
}
