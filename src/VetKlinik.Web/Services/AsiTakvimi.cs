using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

public record AsiTakvimiOgesi(string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? UygulayanHekim);

/// <summary>Bir aşının sıradaki dozu. Gecikti: tarih geçti ama aşı tekrar yapılmadı.</summary>
public record YaklasanDoz(string AsiAdi, DateOnly Tarih, int KalanGun, bool Gecikti);

/// <summary>Hayvanın aşı geçmişi (yeniden eskiye) ve her aşının sıradaki dozu (en yakından uzağa).</summary>
public record AsiTakvimi(string HayvanAd, List<AsiTakvimiOgesi> Gecmis, List<YaklasanDoz> Yaklasan)
{
    /// <summary>
    /// Sıradaki doz her aşının yalnızca en son kaydından alınır: Kuduz 2025'te ve 2026'da yapıldıysa
    /// 2025 kaydının "sonraki doz" tarihi artık geçerli değildir. REST API ve MCP aynı hesabı kullanır.
    /// </summary>
    public static AsiTakvimi Olustur(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var asilar = hayvan.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).ThenByDescending(a => a.Id).ToList();

        var yaklasan = asilar
            .GroupBy(a => a.AsiAdi.Trim().ToLowerInvariant())
            .Select(g => g.First())
            .Where(a => a.SonrakiDozTarihi is not null)
            .Select(a => new YaklasanDoz(a.AsiAdi, a.SonrakiDozTarihi!.Value,
                a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber, a.SonrakiDozTarihi.Value < bugun))
            .OrderBy(d => d.Tarih)
            .ToList();

        return new AsiTakvimi(hayvan.Ad,
            asilar.Select(a => new AsiTakvimiOgesi(a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, a.Veteriner?.TamAd)).ToList(),
            yaklasan);
    }
}
