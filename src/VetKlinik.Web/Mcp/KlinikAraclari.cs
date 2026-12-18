using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Web.Api;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

/// <summary>
/// Yapay zekâ asistanının /mcp üzerinden çağırdığı araçlar. İş kuralları web sitesi ve REST API ile aynı
/// servislerden gelir. /mcp ucuna yalnızca geçerli token ile bağlanılır (Program.cs, "Mcp" politikası).
/// [Authorize(Roles = Uye)] işaretli araçlar yalnızca üyeye görünür ve yalnızca o üyenin kayıtlarında çalışır.
/// </summary>
[McpServerToolType]
public class KlinikAraclari(
    IKlinikServisi klinikServisi, IHizmetServisi hizmetServisi, IVeterinerServisi veterinerServisi,
    IRandevuServisi randevuServisi, IEvcilHayvanServisi hayvanServisi, IMuayeneServisi muayeneServisi)
{
    // ---- Herkese açık araçlar ----

    [McpServerTool(Name = "klinikleri_listele", ReadOnly = true)]
    [Description("Aktif veteriner kliniklerini adres, telefon ve haftalık çalışma saatleriyle listeler.")]
    public async Task<List<KlinikDetayDto>> KlinikleriListele()
    {
        var sonuc = new List<KlinikDetayDto>();
        foreach (var k in (await klinikServisi.ListeleAsync()).Where(k => k.Aktif))
            if (await klinikServisi.GetirAsync(k.Id, calismaSaatleriyle: true) is { } klinik)
                sonuc.Add(KlinikDetayDto.Olustur(klinik));
        return sonuc;
    }

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu aktif hizmetleri süre (dakika) ve ücret (TL) bilgisiyle listeler.")]
    public async Task<List<HizmetDto>> HizmetleriListele(
        [Description("Hizmet adında veya açıklamasında aranacak metin (isteğe bağlı)")] string? arama = null) =>
        (await hizmetServisi.ListeleAsync(new HizmetFiltresi(null, arama, Aktif: true)))
            .Select(h => HizmetDto.Olustur(h)).ToList();

    [McpServerTool(Name = "hekimleri_listele", ReadOnly = true)]
    [Description("Hekimleri uzmanlık alanlarıyla listeler. hizmetId verilirse yalnızca o hizmeti verebilen hekimler döner.")]
    public async Task<List<HekimDto>> HekimleriListele(
        [Description("hizmetleri_listele aracından gelen hizmet Id'si (isteğe bağlı)")] int? hizmetId = null) =>
        hizmetId is int id
            ? (await randevuServisi.HekimSecenekleriAsync(id)).Select(h => new HekimDto(h.Id, h.TamAd, h.Uzmanliklar)).ToList()
            : (await veterinerServisi.ListeleAsync(new VeterinerFiltresi(Aktif: true)))
                .Select(v => new HekimDto(v.Id, v.TamAd, v.Uzmanliklar)).ToList();

    [McpServerTool(Name = "bos_saatleri_bul", ReadOnly = true)]
    [Description("Hekimin verilen gün ve hizmet için boş randevu saatlerini döndürür. Boş saat yoksa mesaj nedenini açıklar.")]
    public async Task<BosSaatlerDto> BosSaatleriBul(
        [Description("Hekim Id'si")] int hekimId,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Tarih, yyyy-AA-gg biçiminde (ör. 2026-12-21)")] DateOnly tarih) =>
        BosSaatlerDto.Olustur(tarih, await randevuServisi.BosSaatleriGetirAsync(hekimId, hizmetId, tarih));

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Verilen gün ve hizmet için boş saati olan hekimleri ve her hekimin boş saatlerini listeler. " +
                 "Kimse uygun değilse mesaj nedenini açıklar (klinik kapalı vb.).")]
    public async Task<UygunHekimlerDto> UygunSaatler(
        [Description("hizmetleri_listele aracından gelen hizmet Id'si")] int hizmetId,
        [Description("Tarih, yyyy-AA-gg biçiminde (ör. 2026-12-21)")] DateOnly tarih) =>
        UygunHekimlerDto.Olustur(hizmetId, tarih, await randevuServisi.UygunHekimlerAsync(hizmetId, tarih));

    // ---- Üye araçları ----

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Üyenin adı verilen evcil hayvanının aşı geçmişini ve sıradaki aşı dozlarını (yaklaşan/geciken) döndürür. " +
                 "Ör. \"Pamuk'un bir sonraki aşısı ne zaman?\" sorusu için.")]
    public async Task<AsiTakvimi> AsiTakvimi(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı (büyük/küçük harf fark etmez)")] string hayvanAdi)
    {
        var sahipId = Kimlik(kullanici);
        var aranan = hayvanAdi.Trim();
        var hayvanlar = await hayvanServisi.ListeleAsync(sahipId);
        var eslesen = hayvanlar.FirstOrDefault(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase))
            ?? throw new McpException($"\"{aranan}\" adında evcil hayvanınız yok. Kayıtlı hayvanlarınız: " +
                                      (hayvanlar.Count == 0 ? "yok" : string.Join(", ", hayvanlar.Select(h => h.Ad))) + ".");
        var hayvan = await hayvanServisi.GetirAsync(eslesen.Id, sahipId) ?? throw new McpException("Evcil hayvan bulunamadı.");
        return Services.AsiTakvimi.Olustur(hayvan);
    }

    [McpServerTool(Name = "hayvanlarimi_listele", ReadOnly = true)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Giriş yapan üyenin evcil hayvanlarını listeler.")]
    public async Task<List<HayvanDto>> HayvanlarimiListele(ClaimsPrincipal kullanici) =>
        (await hayvanServisi.ListeleAsync(Kimlik(kullanici))).Select(HayvanDto.Olustur).ToList();

    [McpServerTool(Name = "hayvan_saglik_gecmisi", ReadOnly = true)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Üyenin bir hayvanının aşı geçmişini, sonraki doz tarihlerini ve muayene notlarını döndürür.")]
    public async Task<HayvanDetayDto> HayvanSaglikGecmisi(
        ClaimsPrincipal kullanici,
        [Description("hayvanlarimi_listele aracından gelen hayvan Id'si")] int hayvanId)
    {
        var hayvan = await hayvanServisi.GetirAsync(hayvanId, Kimlik(kullanici))
            ?? throw new McpException("Evcil hayvan bulunamadı.");
        return HayvanDetayDto.Olustur(hayvan, await muayeneServisi.HayvanGecmisiAsync(hayvanId));
    }

    [McpServerTool(Name = "randevularimi_listele", ReadOnly = true)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Giriş yapan üyenin geçmiş ve yaklaşan randevularını durumlarıyla listeler.")]
    public async Task<List<RandevuDto>> RandevularimiListele(ClaimsPrincipal kullanici) =>
        (await randevuServisi.UyeRandevulariAsync(Kimlik(kullanici))).Select(RandevuDto.Olustur).ToList();

    [McpServerTool(Name = "randevu_al", Destructive = false)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Üye adına randevu talebi oluşturur. Önce bos_saatleri_bul ile uygun saati bulun ve kullanıcıdan onay alın. " +
                 "Talep klinik onaylayana kadar 'Bekliyor' durumundadır.")]
    public async Task<RandevuDto> RandevuAl(
        ClaimsPrincipal kullanici,
        [Description("Hayvan Id'si")] int hayvanId,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Hekim Id'si")] int hekimId,
        [Description("Tarih, yyyy-AA-gg biçiminde")] DateOnly tarih,
        [Description("Saat, SS:dd biçiminde (ör. 10:30)")] string saat,
        [Description("Hekime iletilecek not (isteğe bağlı, en fazla 500 karakter)")] string? not = null)
    {
        if (!TimeOnly.TryParseExact(saat, "HH:mm", out var baslangic))
            throw new McpException("Saat SS:dd biçiminde olmalıdır (ör. 10:30).");
        if (not?.Length > 500)
            throw new McpException("Not en fazla 500 karakter olabilir.");

        var sahipId = Kimlik(kullanici);
        var sonuc = await randevuServisi.OlusturAsync(
            new RandevuGirdisi(hayvanId, hizmetId, hekimId, tarih.ToDateTime(baslangic), not), sahipId);
        if (!sonuc.Basarili)
            throw new McpException(sonuc.Hata!);
        return RandevuDto.Olustur((await randevuServisi.UyeRandevulariAsync(sahipId)).First(r => r.Id == sonuc.Deger));
    }

    [McpServerTool(Name = "randevu_iptal_et", Destructive = true)]
    [Authorize(Roles = Roller.Uye)]
    [Description("Üyenin randevusunu iptal eder; geri alınamaz, önce kullanıcıdan onay alın. En geç 2 saat öncesine kadar yapılabilir.")]
    public async Task<string> RandevuIptalEt(
        ClaimsPrincipal kullanici,
        [Description("randevularimi_listele aracından gelen randevu Id'si")] int randevuId)
    {
        var sonuc = await randevuServisi.UyeIptalEtAsync(randevuId, Kimlik(kullanici));
        return sonuc.Basarili ? "Randevu iptal edildi." : throw new McpException(sonuc.Hata!);
    }

    private static string Kimlik(ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new McpException("Bu araç için üye girişi gerekir.");
}
