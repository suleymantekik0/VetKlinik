using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Data.Seed;

/// <summary>
/// Uygulama açılışında migration'ları uygular; rolleri, admin hesabını ve
/// (veritabanı boşsa) örnek klinik verisini ekler.
/// </summary>
public static class VeriTohumlayici
{
    public static async Task TohumlaAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in Roller.Tumu)
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));

        // 2) Admin hesabı (e-posta ve şifre appsettings.json > AdminHesabi bölümünden)
        var adminEmail = config["AdminHesabi:Email"] ?? throw new InvalidOperationException("AdminHesabi:Email tanımlı değil.");
        var adminSifre = config["AdminHesabi:Sifre"] ?? throw new InvalidOperationException("AdminHesabi:Sifre tanımlı değil.");
        await KullaniciOlusturAsync(userManager, adminEmail, adminSifre, "Sistem", "Yöneticisi", Roller.Admin);

        // 3) Örnek üye ve evcil hayvanları (hesabın hiç hayvanı yoksa eklenir; mevcut veritabanında da çalışır)
        var uyeSifre = config["OrnekVeri:UyeSifre"] ?? "sau";
        var uye = await KullaniciOlusturAsync(userManager, "uye@patiklinik.local", uyeSifre, "Zeynep", "Kaya", Roller.Uye);
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uye.Id))
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            db.EvcilHayvanlar.AddRange(
                new EvcilHayvan
                {
                    SahipId = uye.Id, Ad = "Pamuk", Tur = HayvanTuru.Kedi, Irk = "Van Kedisi",
                    Cinsiyet = Cinsiyet.Disi, DogumTarihi = bugun.AddYears(-3).AddMonths(-2), Kilo = 4.2m,
                    AsiKayitlari =
                    {
                        new AsiKaydi { AsiAdi = "Karma", YapilmaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) },
                        new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-4), SonrakiDozTarihi = bugun.AddMonths(8) }
                    }
                },
                new EvcilHayvan
                {
                    SahipId = uye.Id, Ad = "Karabaş", Tur = HayvanTuru.Kopek, Irk = "Kangal",
                    Cinsiyet = Cinsiyet.Erkek, DogumTarihi = bugun.AddYears(-5), Kilo = 48.5m,
                    Notlar = "Tavuk proteinine alerjisi var.",
                    AsiKayitlari =
                    {
                        new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-13), SonrakiDozTarihi = bugun.AddMonths(-1) }
                    }
                });
            await db.SaveChangesAsync();
        }

        // 4) Örnek klinik verisi (yalnızca ilk çalıştırmada)
        if (await db.Klinikler.AnyAsync()) return;

        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 000 00 00",
            Email = "info@patiklinik.local"
        };
        // Hafta içi 09:00-18:00, Cumartesi 10:00-14:00, Pazar kapalı
        foreach (DayOfWeek gun in Enum.GetValues<DayOfWeek>())
        {
            klinik.CalismaSaatleri.Add(gun switch
            {
                DayOfWeek.Sunday => new KlinikCalismaSaati { Gun = gun, Kapali = true },
                DayOfWeek.Saturday => new KlinikCalismaSaati { Gun = gun, AcilisSaati = new(10, 0), KapanisSaati = new(14, 0) },
                _ => new KlinikCalismaSaati { Gun = gun, AcilisSaati = new(9, 0), KapanisSaati = new(18, 0) }
            });
        }

        var muayene = new Hizmet { Klinik = klinik, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü" };
        var asi = new Hizmet { Klinik = klinik, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500 };
        var kisirlastirma = new Hizmet { Klinik = klinik, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4500 };
        var dis = new Hizmet { Klinik = klinik, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2000 };
        var tiras = new Hizmet { Klinik = klinik, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900 };

        var kucukHayvan = new UzmanlikAlani { Ad = "Küçük Hayvan" };
        var egzotik = new UzmanlikAlani { Ad = "Egzotik Hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var dermatoloji = new UzmanlikAlani { Ad = "Dermatoloji" };
        db.UzmanlikAlanlari.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji);

        var vetSifre = config["OrnekVeri:VeterinerSifre"] ?? "sau";
        var ayseUser = await KullaniciOlusturAsync(userManager, "ayse.yilmaz@patiklinik.local", vetSifre, "Ayşe", "Yılmaz", Roller.Veteriner);
        var mehmetUser = await KullaniciOlusturAsync(userManager, "mehmet.demir@patiklinik.local", vetSifre, "Mehmet", "Demir", Roller.Veteriner);

        var ayse = new Veteriner
        {
            Klinik = klinik, Kullanici = ayseUser, Ad = "Ayşe", Soyad = "Yılmaz",
            Uzmanliklar = { kucukHayvan, dermatoloji },
            Hizmetler = { muayene, asi, tiras }
        };
        var mehmet = new Veteriner
        {
            Klinik = klinik, Kullanici = mehmetUser, Ad = "Mehmet", Soyad = "Demir", Unvan = "Uzm. Vet. Hek.",
            Uzmanliklar = { cerrahi, egzotik },
            Hizmetler = { muayene, asi, kisirlastirma, dis }
        };
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            ayse.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(13, 0) });
            mehmet.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(13, 0), BitisSaati = new(18, 0) });
        }
        ayse.Musaitlikler.Add(new VeterinerMusaitlik { Gun = DayOfWeek.Saturday, BaslangicSaati = new(10, 0), BitisSaati = new(14, 0) });

        db.Klinikler.Add(klinik);
        db.Hizmetler.AddRange(muayene, asi, kisirlastirma, dis, tiras);
        db.Veterinerler.AddRange(ayse, mehmet);
        await db.SaveChangesAsync();

        // 5) Örnek randevular: onay ekranları boş görünmesin (bekleyen, onaylı, not bekleyen ve tamamlanmış)
        var pamuk = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Pamuk");
        var karabas = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Karabaş");
        if (pamuk is null || karabas is null) return;

        var ileri = SonrakiHaftaIci(DateTime.Today.AddDays(1));   // hekimlerin çalıştığı ilk gün
        var geri = SonrakiHaftaIci(DateTime.Today.AddDays(-10));  // geçmişte bir hafta içi
        var gecmisAsi = OrnekRandevu(pamuk, ayse, asi, geri.AddHours(9), RandevuDurumu.Tamamlandi, null);
        gecmisAsi.MuayeneNotu = new MuayeneNotu
        {
            Bulgular = "Genel durumu iyi, ateş yok. Aşı sonrası reaksiyon gözlenmedi.",
            Tani = "Sağlıklı", Tedavi = "Bir gün dinlendirilmesi önerildi.", OlculenKilo = 4.2m
        };
        db.Randevular.AddRange(
            OrnekRandevu(pamuk, ayse, muayene, ileri.AddHours(10), RandevuDurumu.Bekliyor, "İki gündür iştahsız, az su içiyor."),
            OrnekRandevu(karabas, mehmet, dis, ileri.AddHours(14), RandevuDurumu.Onaylandi, null),
            OrnekRandevu(karabas, mehmet, muayene, geri.AddHours(14), RandevuDurumu.Onaylandi, "Arka ayağında aksama var."), // muayene notu bekliyor
            gecmisAsi);
        await db.SaveChangesAsync();
    }

    private static DateTime SonrakiHaftaIci(DateTime gun)
    {
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            gun = gun.AddDays(1);
        return gun.Date;
    }

    private static Randevu OrnekRandevu(EvcilHayvan hayvan, Veteriner hekim, Hizmet hizmet,
        DateTime baslangic, RandevuDurumu durum, string? not) => new()
    {
        EvcilHayvan = hayvan, Veteriner = hekim, Hizmet = hizmet,
        BaslangicZamani = baslangic, BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
        SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret, Durum = durum, SahipNotu = not,
        OlusturmaTarihi = DateTime.Now.AddDays(-12)
    };

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager, string email, string sifre, string ad, string soyad, string rol)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, Ad = ad, Soyad = soyad };
            var sonuc = await userManager.CreateAsync(user, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException($"{email} oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }
        if (!await userManager.IsInRoleAsync(user, rol))
            await userManager.AddToRoleAsync(user, rol);
        return user;
    }
}
