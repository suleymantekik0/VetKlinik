using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tabloları

        // SQLite decimal üzerinde SUM/ORDER BY desteklemez; ciro raporu için double olarak saklıyoruz.
        foreach (var prop in builder.Model.GetEntityTypes()
                     .SelectMany(t => t.GetProperties())
                     .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
        {
            prop.SetProviderClrType(typeof(double));
        }

        // Klinik
        builder.Entity<KlinikCalismaSaati>(e =>
        {
            e.HasOne(x => x.Klinik).WithMany(k => k.CalismaSaatleri)
             .HasForeignKey(x => x.KlinikId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.KlinikId, x.Gun }).IsUnique(); // her gün için tek kayıt
        });

        builder.Entity<Hizmet>()
            .HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);

        // Veteriner
        builder.Entity<Veteriner>(e =>
        {
            e.HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
             .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(v => v.Kullanici).WithMany()
             .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(v => v.KullaniciId).IsUnique();

            // Çoka-çok ilişkiler: ara tablolar otomatik oluşturulur
            e.HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
            e.HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        builder.Entity<UzmanlikAlani>().HasIndex(u => u.Ad).IsUnique();

        builder.Entity<VeterinerMusaitlik>()
            .HasOne(m => m.Veteriner).WithMany(v => v.Musaitlikler)
            .HasForeignKey(m => m.VeterinerId).OnDelete(DeleteBehavior.Cascade);

        // Evcil hayvan ve aşı
        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip).WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AsiKaydi>(e =>
        {
            e.HasOne(a => a.EvcilHayvan).WithMany(h => h.AsiKayitlari)
             .HasForeignKey(a => a.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Veteriner).WithMany()
             .HasForeignKey(a => a.VeterinerId).OnDelete(DeleteBehavior.SetNull);
        });

        // Randevu: geçmiş kayıtlar kaybolmasın diye hekim/hizmet silinmesi engellenir
        builder.Entity<Randevu>(e =>
        {
            e.HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
             .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
             .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

            e.Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani }); // çakışma sorgusu için
        });

        builder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId).OnDelete(DeleteBehavior.Cascade);
    }
}
