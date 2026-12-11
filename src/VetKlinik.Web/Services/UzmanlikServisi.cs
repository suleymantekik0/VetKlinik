using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

public record UzmanlikListeOgesi(int Id, string Ad, int VeterinerSayisi);

public interface IUzmanlikServisi
{
    Task<List<UzmanlikListeOgesi>> ListeleAsync();
    Task<UzmanlikAlani?> GetirAsync(int id);
    Task<IslemSonucu<int>> EkleAsync(string ad);
    Task<IslemSonucu> GuncelleAsync(int id, string ad);
    Task<IslemSonucu> SilAsync(int id);
}

public class UzmanlikServisi(ApplicationDbContext db) : IUzmanlikServisi
{
    public Task<List<UzmanlikListeOgesi>> ListeleAsync() =>
        db.UzmanlikAlanlari.AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new UzmanlikListeOgesi(u.Id, u.Ad, u.Veterinerler.Count))
            .ToListAsync();

    public Task<UzmanlikAlani?> GetirAsync(int id) =>
        db.UzmanlikAlanlari.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public async Task<IslemSonucu<int>> EkleAsync(string ad)
    {
        ad = ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: null))
            return IslemSonucu<int>.Basarisiz($"\"{ad}\" uzmanlık alanı zaten var.");

        var uzmanlik = new UzmanlikAlani { Ad = ad };
        db.UzmanlikAlanlari.Add(uzmanlik);
        await db.SaveChangesAsync();
        return IslemSonucu<int>.Tamam(uzmanlik.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, string ad)
    {
        var uzmanlik = await db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return IslemSonucu.Basarisiz("Uzmanlık alanı bulunamadı.");

        ad = ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: id))
            return IslemSonucu.Basarisiz($"\"{ad}\" uzmanlık alanı zaten var.");

        uzmanlik.Ad = ad;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var uzmanlik = await db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return IslemSonucu.Basarisiz("Uzmanlık alanı bulunamadı.");

        // Hekimlerle olan eşleşmeler ara tablodan otomatik silinir; hekimler etkilenmez
        db.UzmanlikAlanlari.Remove(uzmanlik);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private Task<bool> AdKullaniliyorMuAsync(string ad, int? haricId)
    {
        var aranan = ad.ToLowerInvariant(); // SQLite lower() ile uyumlu olsun diye kültürden bağımsız
        return db.UzmanlikAlanlari.AnyAsync(u => u.Ad.ToLower() == aranan && u.Id != haricId);
    }
}
