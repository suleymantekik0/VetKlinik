namespace VetKlinik.Web.Services;

/// <summary>
/// Servis metotlarının sonucu. İş kuralı ihlalinde exception fırlatmak yerine
/// kullanıcıya gösterilecek mesajı taşır; MVC, REST API ve MCP aynı mesajı kullanır.
/// </summary>
public record IslemSonucu(bool Basarili, string? Hata = null)
{
    public static IslemSonucu Tamam() => new(true);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
}

/// <summary>Başarılıysa bir değer (ör. yeni kaydın Id'si) de döndüren sonuç.</summary>
public record IslemSonucu<T>(bool Basarili, T? Deger, string? Hata = null)
{
    public static IslemSonucu<T> Tamam(T deger) => new(true, deger);
    public static IslemSonucu<T> Basarisiz(string hata) => new(false, default, hata);
}
