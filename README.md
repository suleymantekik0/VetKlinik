# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B221210026 |
| **Ad Soyad** | Süleyman Tekik |
| **Ders Grubu** | A |
| **GitHub** | https://github.com/suleymantekik0/VetKlinik |

## Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama; veteriner kliniklerinin hizmetlerini,
hekimlerin uzmanlık alanlarını ve müsaitliklerini, evcil hayvanların muayene ve aşı geçmişini
ve hayvan sahiplerinin randevularını yönetir. Uygulama ayrıca bir yapay zekâ asistanının
çağırabileceği araçlar sunan bir **MCP (Model Context Protocol) sunucusu** içerir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ — SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- REST API (DTO + doğru HTTP durum kodları)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

### Çalıştırma

```bash
dotnet tool restore
dotnet run --project src/VetKlinik.Web
```

Uygulama ilk açılışta veritabanını oluşturur (migration), rolleri, admin hesabını ve örnek verileri ekler.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | B221210026@sakarya.edu.tr | sau |
| Veteriner | ayse.yilmaz@patiklinik.local | sau |
| Veteriner | mehmet.demir@patiklinik.local | sau |
| Üye (örnek hayvan sahibi) | uye@patiklinik.local | sau |

## Roller ve Yetkiler

| Rol | Yapabildikleri |
|---|---|
| Ziyaretçi | Klinik, hizmet ve hekim bilgilerini görür, üye olur |
| Üye | Evcil hayvanlarını ve aşı geçmişini yönetir, randevu alır/iptal eder, muayene notlarını okur |
| Veteriner | Kendi randevularını onaylar/reddeder, muayene notu girerek tamamlar |
| Admin | Klinik, çalışma saati, hizmet, hekim ve uzmanlıkları yönetir; tüm randevuları görür, onaylar/reddeder |

Giriş yapan herkes **Hesabım** sayfasından şifresini değiştirebilir; üye ve admin ad, soyad ve telefonunu da günceller
(hekim bilgilerini yalnızca admin değiştirir).

## Randevu Kuralları

- Boş saatler; kliniğin çalışma saatleri, hekimin müsaitliği, hizmetin süresi ve hekimin mevcut randevularına göre hesaplanır.
- Çakışma kontrolü kayıt sırasında sunucuda yinelenir; aynı hayvan aynı saatte iki randevu alamaz.
- Randevu en fazla 60 gün sonrasına alınabilir, en geç 2 saat öncesine kadar üye tarafından iptal edilebilir.
- Hizmetin süresi ve ücreti randevuya kopyalanır; hizmet sonradan değişse de eski randevular etkilenmez.

```mermaid
stateDiagram-v2
    [*] --> Bekliyor: Üye talep oluşturur
    Bekliyor --> Onaylandi: Admin / hekim onaylar
    Bekliyor --> Reddedildi: Admin / hekim reddeder (neden zorunlu)
    Bekliyor --> IptalEdildi: Üye iptal eder
    Onaylandi --> IptalEdildi: Üye veya klinik iptal eder
    Onaylandi --> Tamamlandi: Hekim muayene notunu girer
```

## Veritabanı Modeli

```mermaid
erDiagram
    Klinik ||--o{ KlinikCalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlık"
    Veteriner }o--o{ Hizmet : verebilir
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    ApplicationUser |o--o| Veteriner : "giriş hesabı"
    ApplicationUser ||--o{ EvcilHayvan : sahibi
    EvcilHayvan ||--o{ AsiKaydi : "aşı geçmişi"
    Veteriner |o--o{ AsiKaydi : uygular
    EvcilHayvan ||--o{ Randevu : "için"
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : "konusu"
    Randevu ||--o| MuayeneNotu : "sonucu"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string Email
        bool Aktif
    }
    KlinikCalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
        bool Kapali
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string Ad
        string Soyad
        string Unvan
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
        DateTime KayitTarihi
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        Cinsiyet Cinsiyet
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string RedNedeni
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Bulgular
        string Tani
        string Tedavi
        decimal OlculenKilo
    }
```

Çoka-çok ilişkilerin ara tabloları: `VeterinerUzmanliklari`, `VeterinerHizmetleri`.

## Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa**<br>![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Evcil hayvanlarım**<br>![Evcil hayvanlarım](docs/ekran-goruntuleri/02-evcil-hayvanlar.png) |
| **Hayvan detayı ve aşı geçmişi**<br>![Hayvan detayı](docs/ekran-goruntuleri/03-hayvan-detay.png) | **Randevu alma**<br>![Randevu alma](docs/ekran-goruntuleri/04-randevu-al.png) |
| **Randevularım**<br>![Randevularım](docs/ekran-goruntuleri/05-randevularim.png) | **Hekim paneli**<br>![Hekim paneli](docs/ekran-goruntuleri/06-hekim-paneli.png) |
| **Randevu reddetme**<br>![Randevu reddetme](docs/ekran-goruntuleri/07-ret-penceresi.png) | **Muayene notu**<br>![Muayene notu](docs/ekran-goruntuleri/08-muayene.png) |
| **Yönetim paneli**<br>![Yönetim paneli](docs/ekran-goruntuleri/09-yonetim-paneli.png) | **Randevu yönetimi**<br>![Randevu yönetimi](docs/ekran-goruntuleri/10-yonetim-randevular.png) |

## REST API

OpenAPI belgesi uygulama çalışırken `/openapi/v1.json` adresindedir. API, entity yerine DTO döndürür.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/oturum` | — | E-posta ve şifreyle Bearer token alır (1 saat geçerli) |
| GET | `/api/klinikler`, `/api/klinikler/{id}` | — | Klinikler; detayda çalışma saatleri |
| GET | `/api/hizmetler?klinikId=&arama=`, `/api/hizmetler/{id}` | — | Aktif hizmetler |
| POST | `/api/hizmetler` | Admin | Hizmet ekler |
| PUT, DELETE | `/api/hizmetler/{id}` | Admin | Hizmeti günceller / siler |
| GET | `/api/hekimler?klinikId=&uzmanlikId=&arama=`, `/api/hekimler/{id}` | — | Hekimler; detayda hizmet ve müsaitlik |
| GET | `/api/hekimler/{id}/bos-saatler?hizmetId=&tarih=` | — | Boş randevu saatleri |
| GET, POST | `/api/hayvanlar` | Üye | Kendi hayvanlarını listeler / ekler |
| GET, PUT, DELETE | `/api/hayvanlar/{id}` | Üye | Aşı ve muayene geçmişiyle detay / günceller / siler |
| GET, POST | `/api/randevular` | Üye | Kendi randevularını listeler / talep oluşturur |
| GET | `/api/randevular/{id}` | Üye | Tek randevu |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevuyu iptal eder |

**Durum kodları:** `200` başarılı · `201` oluşturuldu (`Location` başlığıyla) · `204` başarılı, içerik yok ·
`400` geçersiz veri · `401` token yok/geçersiz · `403` rol yetersiz · `404` kayıt yok ya da başkasına ait ·
`409` iş kuralı ihlali (ör. dolu saat). Hata ayrıntısı `ProblemDetails` biçiminde döner.

```bash
# Token al
curl -X POST http://localhost:5130/api/oturum \
  -H "Content-Type: application/json" \
  -d '{"email":"uye@patiklinik.local","sifre":"sau"}'

# Yanıttaki accessToken ile randevu talebi oluştur
curl -X POST http://localhost:5130/api/randevular \
  -H "Authorization: Bearer <accessToken>" -H "Content-Type: application/json" \
  -d '{"hayvanId":1,"hizmetId":1,"hekimId":1,"tarih":"2026-12-21","saat":"10:00"}'
```

## MCP Araçları

MCP sunucusu `/mcp` adresinde Streamable HTTP ile çalışır. Araçlar, web sitesi ve REST API ile aynı servisleri
kullanır; bu nedenle randevu kuralları asistan için de geçerlidir. Token'sız bağlanan istemci yalnızca herkese
açık araçları görür. Üye araçları yalnızca token sahibinin kayıtlarında çalışır.

| Araç | Yetki | Açıklama |
|---|---|---|
| `klinikleri_listele` | — | Klinikler ve çalışma saatleri |
| `hizmetleri_listele` | — | Hizmetler, süreleri ve ücretleri |
| `hekimleri_listele` | — | Hekimler; istenirse yalnızca bir hizmeti verebilenler |
| `bos_saatleri_bul` | — | Hekimin belirli bir gündeki boş saatleri |
| `hayvanlarimi_listele` | Üye | Üyenin evcil hayvanları |
| `hayvan_saglik_gecmisi` | Üye | Aşılar, sonraki dozlar ve muayene notları |
| `randevularimi_listele` | Üye | Üyenin randevuları |
| `randevu_al` | Üye | Randevu talebi oluşturur |
| `randevu_iptal_et` | Üye | Randevuyu iptal eder |

Claude Code ile bağlanma (uygulama çalışırken):

```bash
# Herkese açık araçlar
claude mcp add --transport http vetklinik http://localhost:5130/mcp

# Üye araçlarıyla birlikte (token: POST /api/oturum)
claude mcp add --transport http vetklinik http://localhost:5130/mcp \
  --header "Authorization: Bearer <accessToken>"
```

Örnek istek: _"Pamuk için önümüzdeki pazartesi genel muayene randevusu bul, en erken saati al."_
