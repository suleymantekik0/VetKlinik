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

## Veritabanı Modeli

> ER diyagramı ilerleyen günlerde eklenecektir.

Temel varlıklar: `Klinik`, `KlinikCalismaSaati`, `Hizmet`, `Veteriner`, `UzmanlikAlani`,
`VeterinerMusaitlik`, `EvcilHayvan`, `AsiKaydi`, `Randevu`, `MuayeneNotu`, `ApplicationUser`.

## Ekran Görüntüleri

_Eklenecek._

## REST API

_Eklenecek._

## MCP Araçları

_Eklenecek._
