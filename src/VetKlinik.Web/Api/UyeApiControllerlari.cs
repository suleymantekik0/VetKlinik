using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

/// <summary>Üyenin kendi hayvanları. Başkasının hayvanı için 404 döner (varlığı da sızdırılmaz).</summary>
[Route("api/hayvanlar")]
[Tags("Evcil hayvanlar (Üye)")]
[Authorize(Roles = Roller.Uye)]
public class HayvanlarApiController(IEvcilHayvanServisi hayvanServisi, IMuayeneServisi muayeneServisi) : ApiControllerTabani
{
    /// <summary>Giriş yapan üyenin hayvanları.</summary>
    [HttpGet]
    public async Task<List<HayvanDto>> Listele() =>
        (await hayvanServisi.ListeleAsync(KullaniciId)).Select(HayvanDto.Olustur).ToList();

    /// <summary>Hayvan bilgisi, aşı geçmişi ve muayene notları.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<HayvanDetayDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<HayvanDetayDto>> Getir(int id) =>
        await DetayAsync(id) is { } detay ? detay : Bulunamadi("Evcil hayvan bulunamadı.");

    /// <summary>Aşı geçmişi ve her aşının sıradaki dozu (en yakından uzağa; geciken dozlar işaretli).</summary>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType<AsiTakvimi>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<AsiTakvimi>> Asilar(int id) =>
        await hayvanServisi.GetirAsync(id, KullaniciId) is { } hayvan
            ? AsiTakvimi.Olustur(hayvan)
            : Bulunamadi("Evcil hayvan bulunamadı.");

    /// <summary>Yeni hayvan ekler (fotoğraf yalnızca web arayüzünden yüklenir).</summary>
    [HttpPost]
    [ProducesResponseType<HayvanDetayDto>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<HayvanDetayDto>> Ekle(HayvanIstegi istek)
    {
        var sonuc = await hayvanServisi.EkleAsync(istek.EntityeDonustur(KullaniciId), fotograf: null);
        if (!sonuc.Basarili) return KuralIhlali(sonuc.Hata);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Deger }, await DetayAsync(sonuc.Deger));
    }

    /// <summary>Hayvan bilgilerini günceller; mevcut fotoğraf korunur.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Guncelle(int id, HayvanIstegi istek)
    {
        if (await hayvanServisi.GetirAsync(id, KullaniciId) is null) return Bulunamadi("Evcil hayvan bulunamadı.");
        var sonuc = await hayvanServisi.GuncelleAsync(istek.EntityeDonustur(KullaniciId, id), null, fotografiKaldir: false);
        return sonuc.Basarili ? NoContent() : KuralIhlali(sonuc.Hata);
    }

    /// <summary>Hayvanı siler. Yaklaşan randevusu varsa silinemez.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Sil(int id)
    {
        if (await hayvanServisi.GetirAsync(id, KullaniciId) is null) return Bulunamadi("Evcil hayvan bulunamadı.");
        var sonuc = await hayvanServisi.SilAsync(id, KullaniciId);
        return sonuc.Basarili ? NoContent() : KuralIhlali(sonuc.Hata);
    }

    private async Task<HayvanDetayDto?> DetayAsync(int id) =>
        await hayvanServisi.GetirAsync(id, KullaniciId) is { } hayvan
            ? HayvanDetayDto.Olustur(hayvan, await muayeneServisi.HayvanGecmisiAsync(id))
            : null;
}

/// <summary>Üyenin kendi randevuları.</summary>
[Route("api/randevular")]
[Tags("Randevular (Üye)")]
[Authorize(Roles = Roller.Uye)]
public class RandevularApiController(IRandevuServisi randevuServisi) : ApiControllerTabani
{
    /// <summary>Giriş yapan üyenin randevuları, yeniden eskiye.</summary>
    [HttpGet]
    public async Task<List<RandevuDto>> Listele() =>
        (await randevuServisi.UyeRandevulariAsync(KullaniciId)).Select(RandevuDto.Olustur).ToList();

    /// <summary>Tek randevu.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RandevuDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<RandevuDto>> Getir(int id) =>
        await BulAsync(id) is { } randevu ? randevu : Bulunamadi("Randevu bulunamadı.");

    /// <summary>Randevu talebi oluşturur; saat dolu veya uygun değilse 409 döner.</summary>
    [HttpPost]
    [ProducesResponseType<RandevuDto>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuIstegi istek)
    {
        var sonuc = await randevuServisi.OlusturAsync(istek.GirdiyeDonustur(), KullaniciId);
        if (!sonuc.Basarili) return KuralIhlali(sonuc.Hata);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Deger }, await BulAsync(sonuc.Deger));
    }

    /// <summary>Onay bekleyen talebi değiştirir (yeni randevuyla aynı kurallar); saat uygun değilse 409.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<RandevuDto>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<RandevuDto>> Guncelle(int id, RandevuIstegi istek)
    {
        if (await BulAsync(id) is null) return Bulunamadi("Randevu bulunamadı.");
        var sonuc = await randevuServisi.UyeGuncelleAsync(id, istek.GirdiyeDonustur(), KullaniciId);
        return sonuc.Basarili ? (await BulAsync(id))! : KuralIhlali(sonuc.Hata);
    }

    /// <summary>Randevuyu iptal eder (en geç 2 saat öncesine kadar).</summary>
    [HttpPost("{id:int}/iptal")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Iptal(int id)
    {
        if (await BulAsync(id) is null) return Bulunamadi("Randevu bulunamadı.");
        var sonuc = await randevuServisi.UyeIptalEtAsync(id, KullaniciId);
        return sonuc.Basarili ? NoContent() : KuralIhlali(sonuc.Hata);
    }

    private async Task<RandevuDto?> BulAsync(int id) =>
        (await randevuServisi.UyeRandevulariAsync(KullaniciId)).FirstOrDefault(r => r.Id == id) is { } randevu
            ? RandevuDto.Olustur(randevu)
            : null;
}
