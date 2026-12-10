using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>Hizmet listesinde gösterilen özet (entity yerine; randevu ve hekim sayılarıyla).</summary>
public record HizmetListeOgesi(
    int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, bool Aktif,
    int KlinikId, string KlinikAd, int VeterinerSayisi, int RandevuSayisi);

/// <summary>Hizmet listesi filtreleri. Boş bırakılan alan filtrelenmez.</summary>
public record HizmetFiltresi(int? KlinikId = null, string? Arama = null, bool? Aktif = null);

public interface IHizmetServisi
{
    Task<List<HizmetListeOgesi>> ListeleAsync(HizmetFiltresi filtre);
    Task<Hizmet?> GetirAsync(int id);
    Task<IslemSonucu<int>> EkleAsync(Hizmet hizmet);
    Task<IslemSonucu> GuncelleAsync(Hizmet hizmet);
    Task<IslemSonucu> SilAsync(int id);
}

public class HizmetServisi(ApplicationDbContext db) : IHizmetServisi
{
    public async Task<List<HizmetListeOgesi>> ListeleAsync(HizmetFiltresi filtre)
    {
        var sorgu = db.Hizmetler.AsNoTracking().AsQueryable();

        if (filtre.KlinikId is int klinikId)
            sorgu = sorgu.Where(h => h.KlinikId == klinikId);
        if (filtre.Aktif is bool aktif)
            sorgu = sorgu.Where(h => h.Aktif == aktif);
        if (!string.IsNullOrWhiteSpace(filtre.Arama))
        {
            var aranan = filtre.Arama.Trim().ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
            sorgu = sorgu.Where(h => h.Ad.ToLower().Contains(aranan)
                                  || (h.Aciklama != null && h.Aciklama.ToLower().Contains(aranan)));
        }

        return await sorgu
            .OrderByDescending(h => h.Aktif).ThenBy(h => h.Ad)
            .Select(h => new HizmetListeOgesi(
                h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Aktif,
                h.KlinikId, h.Klinik!.Ad,
                h.Veterinerler.Count, h.Randevular.Count))
            .ToListAsync();
    }

    public Task<Hizmet?> GetirAsync(int id) =>
        db.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik)
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

    public async Task<IslemSonucu<int>> EkleAsync(Hizmet hizmet)
    {
        var kontrol = await KontrolEtAsync(hizmet);
        if (!kontrol.Basarili)
            return IslemSonucu<int>.Basarisiz(kontrol.Hata!);

        hizmet.Ad = hizmet.Ad.Trim();
        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        return IslemSonucu<int>.Tamam(hizmet.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await db.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut is null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        var kontrol = await KontrolEtAsync(hizmet);
        if (!kontrol.Basarili)
            return kontrol;

        // Randevusu olan hizmet başka kliniğe taşınırsa geçmiş kayıtlar tutarsız olur.
        if (mevcut.KlinikId != hizmet.KlinikId && await db.Randevular.AnyAsync(r => r.HizmetId == hizmet.Id))
            return IslemSonucu.Basarisiz("Randevusu bulunan bir hizmet başka bir kliniğe taşınamaz.");

        mevcut.KlinikId = hizmet.KlinikId;
        mevcut.Ad = hizmet.Ad.Trim();
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.Aktif = hizmet.Aktif;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        // Randevu kayıtları hizmetin süre/ücret geçmişini taşır; silinirse raporlar bozulur.
        var randevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        if (randevuSayisi > 0)
            return IslemSonucu.Basarisiz(
                $"Bu hizmete ait {randevuSayisi} randevu olduğu için silinemez. " +
                "Yeni randevu alınmasını engellemek için hizmeti pasif yapabilirsiniz.");

        db.Hizmetler.Remove(hizmet); // hekim-hizmet eşleşmeleri ara tablodan otomatik silinir
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    /// <summary>Ekleme ve güncellemede ortak iş kuralları.</summary>
    private async Task<IslemSonucu> KontrolEtAsync(Hizmet hizmet)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            return IslemSonucu.Basarisiz("Seçilen klinik bulunamadı.");

        // Aynı klinikte aynı adla iki hizmet olmasın
        var aranan = hizmet.Ad.Trim().ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
        var ayniAd = await db.Hizmetler.AnyAsync(h =>
            h.KlinikId == hizmet.KlinikId && h.Id != hizmet.Id && h.Ad.ToLower() == aranan);
        if (ayniAd)
            return IslemSonucu.Basarisiz($"Bu klinikte \"{hizmet.Ad.Trim()}\" adında bir hizmet zaten var.");

        return IslemSonucu.Tamam();
    }
}
