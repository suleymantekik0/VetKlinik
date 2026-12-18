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
Örnek veride 1 klinik, 13 hizmet, 7 uzmanlık alanı, 5 hekim, 2 üye ve 3 evcil hayvan ile her durumdan randevular bulunur.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | B221210026@sakarya.edu.tr | sau |
| Veteriner (Küçük Hayvan, Dermatoloji) | defne.aksoy@patiklinik.local | sau |
| Veteriner (Cerrahi, Egzotik Hayvan) | kerem.altintas@patiklinik.local | sau |
| Veteriner (Egzotik Hayvan, Küçük Hayvan) | elifnur.karaca@patiklinik.local | sau |
| Veteriner (Diş Hekimliği, İç Hastalıkları) | baris.tuncel@patiklinik.local | sau |
| Veteriner (Görüntüleme, İç Hastalıkları) | selin.ozdemir@patiklinik.local | sau |
| Üye (Pamuk ve Karabaş'ın sahibi) | uye@patiklinik.local | sau |
| Üye (muhabbet kuşu Limon'un sahibi) | uye2@patiklinik.local | sau |

## Roller ve Yetkiler

| Rol | Yapabildikleri |
|---|---|
| Ziyaretçi | Klinik, hizmet ve hekim bilgilerini görür, üye olur |
| Üye | Evcil hayvanlarını ve aşı kayıtlarını yönetir (ekle, düzenle, sil), randevu alır, onay bekleyen talebini değiştirir, randevusunu iptal eder, muayene notlarını okur |
| Veteriner | Kendi randevularını onaylar/reddeder, muayene notu girerek tamamlar |
| Admin | Klinik, çalışma saati, hizmet, hekim ve uzmanlıkları yönetir; tüm randevuları görür, onaylar/reddeder, sonuçlanmış randevu kayıtlarını siler, hizmet raporunu alır |

Giriş yapan herkes **Hesabım** sayfasından şifresini değiştirebilir; üye ve admin ad, soyad ve telefonunu da günceller
(hekim bilgilerini yalnızca admin değiştirir).

## Randevu Kuralları

- Boş saatler; kliniğin çalışma saatleri, hekimin müsaitliği, hizmetin süresi ve hekimin mevcut randevularına göre hesaplanır.
- Çakışma kontrolü kayıt sırasında sunucuda yinelenir; aynı hayvan aynı saatte iki randevu alamaz.
- Randevu en fazla 60 gün sonrasına alınabilir, en geç 2 saat öncesine kadar üye tarafından iptal edilebilir.
- Onay bekleyen talep aynı süre içinde değiştirilebilir (hayvan, hizmet, hekim, tarih/saat); yeni randevuyla aynı kontrollerden geçer.
- Reddedilen, iptal edilen veya süresi geçen randevu kaydını yalnızca admin silebilir; tamamlanan randevu muayene kaydı olduğu için silinemez.
- Hizmetin süresi ve ücreti randevuya kopyalanır; hizmet sonradan değişse de eski randevular etkilenmez.
- Her hizmetin bir görseli vardır: örnek hizmetler `wwwroot/img/hizmetler` altındaki hazır çizimleri kullanır; admin kendi görselini (JPG/PNG/WEBP, en fazla 2 MB, dosya imzası kontrol edilir) yükleyebilir veya kaldırabilir.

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
        string GorselYolu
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
Filtreleme ve raporlama LINQ sorgularıyla servis katmanında yapılır (ör. hekim listesinde klinik/uzmanlık/ad süzmesi,
uygun hekim araması, hizmet bazında gruplanan randevu sayısı ve ciro raporu).

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/oturum` | — | E-posta ve şifreyle Bearer token alır (1 saat geçerli) |
| GET | `/api/klinikler`, `/api/klinikler/{id}` | — | Klinikler; detayda çalışma saatleri |
| GET | `/api/hizmetler?klinikId=&arama=`, `/api/hizmetler/{id}` | — | Aktif hizmetler |
| POST | `/api/hizmetler` | Admin | Hizmet ekler |
| PUT, DELETE | `/api/hizmetler/{id}` | Admin | Hizmeti günceller / siler |
| GET | `/api/hekimler?klinikId=&uzmanlikId=&arama=`, `/api/hekimler/{id}` | — | Hekimler; detayda hizmet ve müsaitlik |
| GET | `/api/hekimler/{id}/bos-saatler?hizmetId=&tarih=` | — | Hekimin boş randevu saatleri |
| GET | `/api/hizmetler/{id}/uygun-hekimler?tarih=` | — | Belirli bir günde, seçilen hizmet için boş saati olan hekimler |
| GET, POST | `/api/hayvanlar` | Üye | Kendi hayvanlarını listeler / ekler |
| GET, PUT, DELETE | `/api/hayvanlar/{id}` | Üye | Aşı ve muayene geçmişiyle detay / günceller / siler |
| GET | `/api/hayvanlar/{id}/asilar` | Üye | Aşı geçmişi ve yaklaşan (veya geciken) aşı dozları |
| GET, POST | `/api/randevular` | Üye | Kendi randevularını listeler / talep oluşturur |
| GET, PUT | `/api/randevular/{id}` | Üye | Tek randevu / onay bekleyen talebi değiştirir |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevuyu iptal eder |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro (ciroya tamamlananlar girer) |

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

# Pamuk'un aşı geçmişi ve yaklaşan aşıları
curl http://localhost:5130/api/hayvanlar/1/asilar -H "Authorization: Bearer <accessToken>"
```

Örnek cevap (`200 OK`, örnek verilerle):

```json
{
  "hayvanAd": "Pamuk",
  "gecmis": [
    { "asiAdi": "Kuduz", "yapilmaTarihi": "2026-08-18", "sonrakiDozTarihi": "2027-08-18", "uygulayanHekim": null },
    { "asiAdi": "Karma", "yapilmaTarihi": "2026-01-18", "sonrakiDozTarihi": "2027-01-07", "uygulayanHekim": null }
  ],
  "yaklasan": [
    { "asiAdi": "Karma", "tarih": "2027-01-07", "kalanGun": 20, "gecikti": false },
    { "asiAdi": "Kuduz", "tarih": "2027-08-18", "kalanGun": 243, "gecikti": false }
  ]
}
```

Başka bir üyenin hayvanı istenirse `404 Not Found` döner; hatalı veri `400`, dolu saate randevu `409` alır:

```json
{ "title": "İşlem yapılamadı", "status": 409, "detail": "22.12.2026 10:00 artık uygun değil; lütfen başka bir saat seçin." }
```

## MCP Araçları

MCP sunucusu `/mcp` adresinde Streamable HTTP ile çalışır. Araçlar, web sitesi ve REST API ile aynı servisleri
kullanır; bu nedenle randevu kuralları asistan için de geçerlidir. Uç yetkilendirme ile korunur: token'sız istek
`401` alır (token: `POST /api/oturum`). Üye araçları yalnızca üye token'ıyla görünür ve yalnızca o üyenin kayıtlarında çalışır.

| Araç | Yetki | Açıklama |
|---|---|---|
| `klinikleri_listele` | — | Klinikler ve çalışma saatleri |
| `hizmetleri_listele` | — | Hizmetler, süreleri ve ücretleri |
| `hekimleri_listele` | — | Hekimler; istenirse yalnızca bir hizmeti verebilenler |
| `bos_saatleri_bul` | — | Hekimin belirli bir gündeki boş saatleri |
| `uygun_saatler` | — | Verilen gün ve hizmet için boş olan hekimler ve saatleri |
| `asi_takvimi` | Üye | Adı verilen hayvanın geçmiş ve yaklaşan aşıları ("Pamuk'un bir sonraki aşısı ne zaman?") |
| `hayvanlarimi_listele` | Üye | Üyenin evcil hayvanları |
| `hayvan_saglik_gecmisi` | Üye | Aşılar, sonraki dozlar ve muayene notları |
| `randevularimi_listele` | Üye | Üyenin randevuları |
| `randevu_al` | Üye | "Bekliyor" durumunda randevu talebi oluşturur; çakışma varsa nedenini açıklar |
| `randevu_iptal_et` | Üye | Randevuyu iptal eder |

"—" ile gösterilen araçlar giriş yapmış her kullanıcıya açıktır. Bağlanma (uygulama çalışırken, token: `POST /api/oturum`):

```bash
# MCP Inspector: Transport "Streamable HTTP", URL http://localhost:5130/mcp,
# Authentication bölümünde "Authorization: Bearer <accessToken>"
npx @modelcontextprotocol/inspector

# Claude Code
claude mcp add --transport http vetklinik http://localhost:5130/mcp \
  --header "Authorization: Bearer <accessToken>"
```

MCP Inspector'dan `asi_takvimi` aracının çağrılması:

![MCP Inspector ile asi_takvimi](docs/ekran-goruntuleri/11-mcp-inspector.png)

Örnek istek: _"Pamuk için önümüzdeki pazartesi genel muayene randevusu bul, en erken saati al."_
