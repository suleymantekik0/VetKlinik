using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

/// <summary>Muayenede uygulanan aşı (isteğe bağlı).</summary>
public record MuayeneAsiGirdisi(string AsiAdi, DateOnly? SonrakiDozTarihi);

/// <summary>Hekimin girdiği muayene kaydı (formdan bağımsız; REST API ve MCP de kullanabilir).</summary>
public record MuayeneGirdisi(
    int RandevuId, string Bulgular, string? Tani, string? Tedavi, decimal? OlculenKilo, MuayeneAsiGirdisi? Asi);

public interface IMuayeneServisi
{
    /// <summary>Hekimin kendi randevusu; hayvan, sahip, aşılar ve varsa muayene notuyla. Başkasınınki null döner.</summary>
    Task<Randevu?> HekimRandevusuAsync(int randevuId, int hekimId);

    /// <summary>
    /// Saati gelmiş onaylı randevuya not ekleyip randevuyu "Tamamlandı" yapar;
    /// zaten tamamlanmışsa notu günceller.
    /// </summary>
    Task<IslemSonucu> KaydetAsync(MuayeneGirdisi girdi, int hekimId);

    /// <summary>Hayvanın tamamlanmış ve notu girilmiş muayeneleri, yeniden eskiye.</summary>
    Task<List<Randevu>> HayvanGecmisiAsync(int hayvanId);

    /// <summary>Üyenin kendi hayvanına ait muayene kaydı (not girilmemişse null).</summary>
    Task<Randevu?> UyeMuayenesiAsync(int randevuId, string sahipId);
}

public class MuayeneServisi(ApplicationDbContext db) : IMuayeneServisi
{
    public Task<Randevu?> HekimRandevusuAsync(int randevuId, int hekimId) =>
        db.Randevular.AsNoTracking()
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AsiKayitlari)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.VeterinerId == hekimId);

    public async Task<IslemSonucu> KaydetAsync(MuayeneGirdisi girdi, int hekimId)
    {
        var randevu = await db.Randevular
            .Include(r => r.MuayeneNotu)
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == girdi.RandevuId && r.VeterinerId == hekimId);
        if (randevu is null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return IslemSonucu.Basarisiz(
                $"Muayene notu yalnızca onaylı randevuya girilebilir (bu randevu: {randevu.Durum.GorunenAd()}).");
        if (randevu.BaslangicZamani > DateTime.Now)
            return IslemSonucu.Basarisiz("Randevu saati gelmeden muayene notu girilemez.");
        if (string.IsNullOrWhiteSpace(girdi.Bulgular))
            return IslemSonucu.Basarisiz("Bulgular zorunludur.");

        if (girdi.Asi is not null)
        {
            // Aşı kaydı randevuya bağlı tutulmadığı için düzenlemede tekrar eklenirse çift kayıt oluşur
            if (randevu.Durum == RandevuDurumu.Tamamlandi)
                return IslemSonucu.Basarisiz("Aşı kaydı yalnızca muayene tamamlanırken eklenebilir.");

            var asiTarihi = DateOnly.FromDateTime(randevu.BaslangicZamani);
            if (string.IsNullOrWhiteSpace(girdi.Asi.AsiAdi))
                return IslemSonucu.Basarisiz("Sonraki doz tarihi için aşı adı da girilmelidir.");
            if (girdi.Asi.SonrakiDozTarihi is DateOnly sonraki && sonraki <= asiTarihi)
                return IslemSonucu.Basarisiz("Sonraki doz tarihi, muayene tarihinden sonra olmalıdır.");

            db.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = randevu.EvcilHayvanId,
                VeterinerId = hekimId, // hekim kaydı: hayvan sahibi silemez
                AsiAdi = girdi.Asi.AsiAdi.Trim(),
                YapilmaTarihi = asiTarihi,
                SonrakiDozTarihi = girdi.Asi.SonrakiDozTarihi
            });
        }

        var not = randevu.MuayeneNotu ??= new MuayeneNotu();
        var kiloDegisti = girdi.OlculenKilo != not.OlculenKilo;
        not.Bulgular = girdi.Bulgular.Trim();
        not.Tani = BosIseNull(girdi.Tani);
        not.Tedavi = BosIseNull(girdi.Tedavi);
        not.OlculenKilo = girdi.OlculenKilo;
        randevu.Durum = RandevuDurumu.Tamamlandi;

        // Hayvanın güncel kilosu yalnızca en son ölçümle değişir; eski bir notun düzeltilmesi onu geri almaz
        if (kiloDegisti && girdi.OlculenKilo is decimal kilo)
        {
            var dahaYeniOlcumVar = await db.MuayeneNotlari.AnyAsync(m =>
                m.Randevu!.EvcilHayvanId == randevu.EvcilHayvanId && m.OlculenKilo != null
                && m.Randevu.BaslangicZamani > randevu.BaslangicZamani);
            if (!dahaYeniOlcumVar)
                randevu.EvcilHayvan!.Kilo = kilo;
        }

        await db.SaveChangesAsync(); // not, durum, kilo ve aşı tek işlemde kaydedilir
        return IslemSonucu.Tamam();
    }

    public Task<List<Randevu>> HayvanGecmisiAsync(int hayvanId) =>
        db.Randevular.AsNoTracking()
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .Where(r => r.EvcilHayvanId == hayvanId && r.Durum == RandevuDurumu.Tamamlandi && r.MuayeneNotu != null)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

    public Task<Randevu?> UyeMuayenesiAsync(int randevuId, string sahipId) =>
        db.Randevular.AsNoTracking()
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId && r.MuayeneNotu != null);

    private static string? BosIseNull(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}
