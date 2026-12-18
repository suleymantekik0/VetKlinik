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

        // Görsel alanı sonradan eklendi: görseli olmayan hizmetlere, adına uyan hazır çizim varsa o atanır
        var wwwroot = sp.GetRequiredService<IWebHostEnvironment>().WebRootPath;
        foreach (var hizmet in await db.Hizmetler.Where(h => h.GorselYolu == null).ToListAsync())
            if (File.Exists(Path.Combine(wwwroot, "img", "hizmetler", DosyaAdi(hizmet.Ad) + ".svg")))
                hizmet.GorselYolu = $"/img/hizmetler/{DosyaAdi(hizmet.Ad)}.svg";
        await db.SaveChangesAsync();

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

        // 3b) İkinci örnek üye: egzotik hayvan sahibi (sahiplik kontrolünü iki hesapla denemek için)
        var uye2 = await KullaniciOlusturAsync(userManager, "uye2@patiklinik.local", uyeSifre, "Emre", "Şahin", Roller.Uye);
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uye2.Id))
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            db.EvcilHayvanlar.Add(new EvcilHayvan
            {
                SahipId = uye2.Id, Ad = "Limon", Tur = HayvanTuru.Kus, Irk = "Muhabbet Kuşu",
                Cinsiyet = Cinsiyet.Erkek, DogumTarihi = bugun.AddYears(-1).AddMonths(-4), Kilo = 0.04m,
                Notlar = "Kafes dışında uçmayı seviyor."
            });
            await db.SaveChangesAsync();
        }

        // 4) Örnek klinik verisi (yalnızca ilk çalıştırmada)
        if (await db.Klinikler.AnyAsync()) return;

        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Kemalpaşa Mah. Üniversite Cad. No: 12, Serdivan / Sakarya",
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

        // Her hizmetin hazır çizimi wwwroot/img/hizmetler altında, dosya adı hizmet adından üretilir (ör. "Aşı Uygulaması" → asi-uygulamasi.svg)
        Hizmet H(string ad, int sure, decimal ucret, string aciklama) =>
            new() { Klinik = klinik, Ad = ad, SureDakika = sure, Ucret = ucret, Aciklama = aciklama, GorselYolu = $"/img/hizmetler/{DosyaAdi(ad)}.svg" };
        var muayene = H("Genel Muayene", 30, 750, "Fiziksel muayene, ateş, kilo ve genel sağlık kontrolü.");
        var asi = H("Aşı Uygulaması", 15, 500, "Karma, kuduz, lösemi gibi aşıların uygulanması ve aşı takviminin planlanması.");
        var kisirlastirma = H("Kısırlaştırma", 120, 4500, "Genel anestezi altında kısırlaştırma operasyonu ve operasyon sonrası kontrol.");
        var dis = H("Diş Temizliği", 60, 2000, "Ultrasonik diş taşı temizliği ve ağız içi muayene.");
        var tiras = H("Tıraş ve Bakım", 45, 900, "Tüy tıraşı, yıkama, tarama ve kulak temizliği.");
        var dermatolojik = H("Dermatolojik Muayene", 40, 1000, "Kaşıntı, tüy dökülmesi ve deri lezyonları için deri kazıntısı ve muayene.");
        var egzotikMuayene = H("Egzotik Hayvan Muayenesi", 30, 950, "Kuş, kemirgen ve sürüngenler için türüne özel sağlık kontrolü.");
        var kanTahlili = H("Kan Tahlili", 20, 650, "Hemogram ve biyokimya paneli; sonuçlar aynı gün hekimle değerlendirilir.");
        var ultrason = H("Ultrason", 30, 1200, "Karın içi organların ve gebeliğin ultrason ile görüntülenmesi.");
        var rontgen = H("Röntgen", 20, 1100, "Kemik, eklem ve göğüs bölgesinin dijital röntgen çekimi.");
        var mikrocip = H("Mikroçip Takılması", 15, 400, "Kimlik mikroçipinin takılması ve kayıt işlemi.");
        var parazit = H("İç ve Dış Parazit Uygulaması", 15, 350, "Pire, kene ve iç parazitlere karşı koruyucu uygulama.");
        var tirnak = H("Pati ve Tırnak Bakımı", 20, 300, "Tırnak kesimi ve pati arası tüy bakımı.");
        var hizmetler = new[] { muayene, asi, kisirlastirma, dis, tiras, dermatolojik, egzotikMuayene, kanTahlili, ultrason, rontgen, mikrocip, parazit, tirnak };

        var kucukHayvan = new UzmanlikAlani { Ad = "Küçük Hayvan" };
        var egzotik = new UzmanlikAlani { Ad = "Egzotik Hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var dermatoloji = new UzmanlikAlani { Ad = "Dermatoloji" };
        var icHastaliklari = new UzmanlikAlani { Ad = "İç Hastalıkları" };
        var goruntuleme = new UzmanlikAlani { Ad = "Görüntüleme (Radyoloji)" };
        var disHekimligi = new UzmanlikAlani { Ad = "Diş Hekimliği" };
        db.UzmanlikAlanlari.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji, icHastaliklari, goruntuleme, disHekimligi);

        var vetSifre = config["OrnekVeri:VeterinerSifre"] ?? "sau";
        async Task<Veteriner> Hekim(string eposta, string unvan, string ad, string soyad, string telefon, string biyografi,
            UzmanlikAlani[] uzmanliklar, Hizmet[] verdigi, params (DayOfWeek Gun, int Bas, int Bit)[] musaitlik)
        {
            var hesap = await KullaniciOlusturAsync(userManager, eposta, vetSifre, ad, soyad, Roller.Veteriner);
            var v = new Veteriner
            {
                Klinik = klinik, Kullanici = hesap, Unvan = unvan, Ad = ad, Soyad = soyad,
                Telefon = telefon, Biyografi = biyografi
            };
            foreach (var u in uzmanliklar) v.Uzmanliklar.Add(u);
            foreach (var h in verdigi) v.Hizmetler.Add(h);
            foreach (var (gun, bas, bit) in musaitlik)
                v.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = new(bas, 0), BitisSaati = new(bit, 0) });
            return v;
        }
        var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        var defne = await Hekim("defne.aksoy@patiklinik.local", "Vet. Hek.", "Defne", "Aksoy", "0264 000 00 11",
            "Kedi ve köpeklerde koruyucu hekimlik ve deri hastalıkları üzerine çalışıyor. Aşı takvimi ve alerji takibinde deneyimli.",
            [kucukHayvan, dermatoloji], [muayene, asi, tiras, dermatolojik, mikrocip, parazit, tirnak],
            [.. haftaIci.Select(g => (g, 9, 13)), (DayOfWeek.Saturday, 10, 14)]);
        var kerem = await Hekim("kerem.altintas@patiklinik.local", "Uzm. Vet. Hek.", "Kerem", "Altıntaş", "0264 000 00 12",
            "Yumuşak doku cerrahisi ve kısırlaştırma operasyonlarında 10 yılı aşkın deneyime sahip cerrahi uzmanı.",
            [cerrahi, egzotik], [muayene, asi, kisirlastirma, dis, rontgen],
            [.. haftaIci.Select(g => (g, 13, 18))]);
        var elif = await Hekim("elifnur.karaca@patiklinik.local", "Vet. Hek.", "Elif Nur", "Karaca", "0264 000 00 13",
            "Kuş, tavşan, kemirgen ve sürüngen hastalarla ilgileniyor; egzotik türlerin beslenme ve barınma danışmanlığını veriyor.",
            [egzotik, kucukHayvan], [muayene, asi, egzotikMuayene, tirnak, parazit],
            [(DayOfWeek.Monday, 9, 17), (DayOfWeek.Wednesday, 9, 17), (DayOfWeek.Friday, 9, 17)]);
        var baris = await Hekim("baris.tuncel@patiklinik.local", "Dr. Vet. Hek.", "Barış", "Tunçel", "0264 000 00 14",
            "Ağız ve diş sağlığı ile iç hastalıkları alanında doktora yaptı. Kronik hastalıkların takibini yürütüyor.",
            [disHekimligi, icHastaliklari], [muayene, dis, kanTahlili],
            [(DayOfWeek.Tuesday, 9, 18), (DayOfWeek.Thursday, 9, 18), (DayOfWeek.Saturday, 10, 14)]);
        var selin = await Hekim("selin.ozdemir@patiklinik.local", "Uzm. Vet. Hek.", "Selin", "Özdemir", "0264 000 00 15",
            "Ultrason ve röntgen ile tanı koyma üzerine uzmanlaştı; görüntüleme gerektiren vakalarda diğer hekimlere destek veriyor.",
            [goruntuleme, icHastaliklari], [ultrason, rontgen, kanTahlili],
            [.. haftaIci.Take(4).Select(g => (g, 10, 16))]);

        db.Klinikler.Add(klinik);
        db.Hizmetler.AddRange(hizmetler);
        db.Veterinerler.AddRange(defne, kerem, elif, baris, selin);
        await db.SaveChangesAsync();

        // 5) Örnek randevular: onay ekranları ve raporlar boş görünmesin (her durumdan en az bir kayıt)
        var pamuk = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Pamuk");
        var karabas = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Karabaş");
        var limon = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == uye2.Id && h.Ad == "Limon");
        if (pamuk is null || karabas is null || limon is null) return;

        var ileri = SonrakiGun(DateTime.Today.AddDays(1), DayOfWeek.Monday);    // gelecekteki ilk pazartesi
        var geri = SonrakiGun(DateTime.Today.AddDays(-14), DayOfWeek.Monday);   // iki hafta önceki pazartesi

        Randevu Tamamlanan(EvcilHayvan hayvan, Veteriner hekim, Hizmet hizmet, DateTime zaman,
            string bulgular, string? tani, string? tedavi, decimal? kilo)
        {
            var r = OrnekRandevu(hayvan, hekim, hizmet, zaman, RandevuDurumu.Tamamlandi, null);
            r.MuayeneNotu = new MuayeneNotu { Bulgular = bulgular, Tani = tani, Tedavi = tedavi, OlculenKilo = kilo };
            return r;
        }

        var reddedilen = OrnekRandevu(pamuk, defne, tiras, ileri.AddDays(4).AddHours(11), RandevuDurumu.Reddedildi, "Yaz öncesi kısa tıraş istiyoruz.");
        reddedilen.RedNedeni = "Hekim o gün kongrede; lütfen başka bir gün seçin.";
        var iptal = OrnekRandevu(karabas, baris, kanTahlili, geri.AddDays(3).AddHours(10), RandevuDurumu.IptalEdildi, null);

        db.Randevular.AddRange(
            // Gelecek: onay bekleyen ve onaylanmış talepler
            OrnekRandevu(pamuk, defne, muayene, ileri.AddHours(10), RandevuDurumu.Bekliyor, "İki gündür iştahsız, az su içiyor."),
            OrnekRandevu(karabas, kerem, dis, ileri.AddHours(14), RandevuDurumu.Onaylandi, null),
            OrnekRandevu(limon, elif, egzotikMuayene, ileri.AddDays(2).AddHours(11), RandevuDurumu.Bekliyor, "Tüylerini yolmaya başladı."),
            OrnekRandevu(karabas, selin, ultrason, ileri.AddDays(1).AddHours(11), RandevuDurumu.Onaylandi, "Karın bölgesinde hassasiyet var."),
            reddedilen,
            // Geçmiş: muayene notu bekleyen onaylı randevu, tamamlananlar ve iptal
            OrnekRandevu(karabas, kerem, muayene, geri.AddHours(14), RandevuDurumu.Onaylandi, "Arka ayağında aksama var."),
            Tamamlanan(pamuk, defne, asi, geri.AddHours(9), "Genel durumu iyi, ateş yok. Aşı sonrası reaksiyon gözlenmedi.",
                "Sağlıklı", "Bir gün dinlendirilmesi önerildi.", 4.2m),
            Tamamlanan(pamuk, defne, dermatolojik, geri.AddDays(1).AddHours(10), "Boyun bölgesinde kızarıklık ve tüy kaybı.",
                "Alerjik dermatit", "Hipoalerjenik mama ve 10 gün antihistaminik.", 4.1m),
            Tamamlanan(karabas, baris, kanTahlili, geri.AddDays(1).AddHours(15), "Hemogram ve biyokimya değerleri normal sınırlarda.",
                "Sağlıklı", null, 48.0m),
            Tamamlanan(limon, elif, egzotikMuayene, geri.AddDays(2).AddHours(9), "Gagası ve tırnakları uzamış, tüy yapısı iyi.",
                null, "Gaga ve tırnak törpülendi; kafese kalamar kemiği konması önerildi.", 0.04m),
            iptal);
        await db.SaveChangesAsync();
    }

    /// <summary>"İç ve Dış Parazit Uygulaması" → "ic-ve-dis-parazit-uygulamasi"</summary>
    private static string DosyaAdi(string ad)
    {
        var harfler = ad.ToLower(new System.Globalization.CultureInfo("tr-TR"))
            .Replace('ç', 'c').Replace('ğ', 'g').Replace('ı', 'i').Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u')
            .Select(c => char.IsLetterOrDigit(c) ? c : '-');
        return string.Join("-", new string(harfler.ToArray()).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }

    private static DateTime SonrakiGun(DateTime gun, DayOfWeek hedef)
    {
        while (gun.DayOfWeek != hedef)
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
