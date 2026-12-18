using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Localization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Data.Seed;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQLite - parola içermeyen dosya tabanlı bağlantı dizesi)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity + roller
// (AddDefaultIdentity yerine AddIdentity: hazır İngilizce hesap sayfaları siteye eklenmez)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>();
builder.Services.AddRazorPages(); // Areas/Identity altındaki giriş, üyelik ve hesap sayfaları

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// REST API ve MCP istemcileri çerez yerine Bearer token kullanır (token: POST /api/oturum)
builder.Services.AddAuthentication().AddBearerToken(IdentityConstants.BearerScheme);

// /mcp yalnızca geçerli Bearer token ile kullanılabilir (token: POST /api/oturum); token'sız istek 401 alır
builder.Services.AddAuthorizationBuilder().AddPolicy("Mcp", p => p
    .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
    .RequireAuthenticatedUser());
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .AddAuthorizationFilters()
    .WithTools<KlinikAraclari>();

builder.Services.AddOpenApi(); // /openapi/v1.json

builder.Services.AddControllersWithViews(options =>
{
    // Model binding hata mesajları (ör. sayı alanına harf girilmesi) Türkçe olsun
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanına bir sayı girilmelidir.");
    m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alana bir sayı girilmelidir.");
})
// API'de enum'lar sayı değil ad olarak görünür: "tur": "Kedi"
.AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(null, allowIntegerValues: false)));

// İş kuralları servis katmanında: MVC, REST API ve MCP araçları aynı servisleri kullanır
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<IHizmetServisi, HizmetServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IUzmanlikServisi, UzmanlikServisi>();
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IMuayeneServisi, MuayeneServisi>();
builder.Services.AddSingleton<IFotografDeposu, FotografDeposu>();

// Türkçe karakterler (ş, ğ, ı...) HTML çıktısında &#x15F; gibi kodlanmasın
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// Migration + roller + admin + örnek veri
await VeriTohumlayici.TohumlaAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Bulunamayan sayfa vb. için Türkçe hata sayfası; API ve MCP kendi yanıtını aynen döndürür
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    site => site.UseStatusCodePagesWithReExecute("/Home/DurumKodu/{0}"));

app.UseHttpsRedirection();

// Sunucunun bölge ayarından bağımsız olarak tr-TR: ondalık ayırıcı virgül, ₺ biçimi, Türkçe gün adları
var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = [trKultur],
    SupportedUICultures = [trKultur]
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapOpenApi();
app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
