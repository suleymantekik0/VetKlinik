namespace VetKlinik.Web.Services;

/// <summary>Yüklenen resimleri wwwroot/uploads altında saklar: evcil hayvan fotoğrafları ve hizmet görselleri.</summary>
public interface IFotografDeposu
{
    /// <summary>
    /// Dosyayı doğrular ve kaydeder; başarılıysa web yolunu (ör. /uploads/hayvanlar/x.jpg) döndürür.
    /// klasor: FotografDeposu.Hayvanlar veya FotografDeposu.Hizmetler.
    /// </summary>
    Task<IslemSonucu<string>> KaydetAsync(IFormFile dosya, string klasor = FotografDeposu.Hayvanlar);

    /// <summary>Daha önce kaydedilmiş fotoğrafı siler (yol boşsa veya klasör dışındaysa bir şey yapmaz).</summary>
    void Sil(string? webYolu);
}

public class FotografDeposu(IWebHostEnvironment env) : IFotografDeposu
{
    public const string Hayvanlar = "hayvanlar";
    public const string Hizmetler = "hizmetler";
    private static readonly string[] Klasorler = [Hayvanlar, Hizmetler];
    public const long EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB

    // Uzantıya güvenmek yetmez: dosyanın ilk baytları da gerçek resim imzasıyla karşılaştırılır.
    private static readonly Dictionary<string, byte[][]> Imzalar = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]] // "RIFF" (devamında "WEBP" ayrıca kontrol edilir)
    };

    private string FizikselKlasor(string klasor) => Path.Combine(env.WebRootPath, "uploads", klasor);

    public async Task<IslemSonucu<string>> KaydetAsync(IFormFile dosya, string klasor = Hayvanlar)
    {
        if (!Klasorler.Contains(klasor))
            throw new ArgumentException("Geçersiz yükleme klasörü.", nameof(klasor));
        if (dosya.Length == 0)
            return IslemSonucu<string>.Basarisiz("Seçilen fotoğraf dosyası boş.");
        if (dosya.Length > EnBuyukBoyut)
            return IslemSonucu<string>.Basarisiz("Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName);
        if (!Imzalar.TryGetValue(uzanti, out var imzalar))
            return IslemSonucu<string>.Basarisiz("Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.");

        var baslik = new byte[12];
        await using (var okuma = dosya.OpenReadStream())
        {
            var okunan = await okuma.ReadAtLeastAsync(baslik, baslik.Length, throwOnEndOfStream: false);
            var gecerli = imzalar.Any(i => okunan >= i.Length && baslik.AsSpan(0, i.Length).SequenceEqual(i));
            if (gecerli && uzanti.Equals(".webp", StringComparison.OrdinalIgnoreCase))
                gecerli = okunan >= 12 && baslik.AsSpan(8, 4).SequenceEqual("WEBP"u8);
            if (!gecerli)
                return IslemSonucu<string>.Basarisiz("Dosya geçerli bir resim değil.");
        }

        // Kullanıcının verdiği ad kullanılmaz (yol enjeksiyonu ve çakışma olmasın)
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti.ToLowerInvariant()}";
        Directory.CreateDirectory(FizikselKlasor(klasor));
        await using (var yazma = File.Create(Path.Combine(FizikselKlasor(klasor), dosyaAdi)))
            await dosya.CopyToAsync(yazma);

        return IslemSonucu<string>.Tamam($"/uploads/{klasor}/{dosyaAdi}");
    }

    public void Sil(string? webYolu)
    {
        // Yalnızca yüklenen dosyalar silinir; /img altındaki hazır çizimlere dokunulmaz
        var klasor = Klasorler.FirstOrDefault(k => webYolu?.StartsWith($"/uploads/{k}/", StringComparison.Ordinal) == true);
        if (klasor is null)
            return;

        var dosyaAdi = Path.GetFileName(webYolu); // "../" gibi parçalar atılır
        var yol = Path.Combine(FizikselKlasor(klasor), dosyaAdi!);
        if (File.Exists(yol))
            File.Delete(yol);
    }
}
