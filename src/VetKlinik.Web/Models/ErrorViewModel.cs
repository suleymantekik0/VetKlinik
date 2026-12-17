namespace VetKlinik.Web.Models;

public class ErrorViewModel
{
    public string Baslik { get; set; } = "Beklenmeyen bir hata oluştu";
    public string Mesaj { get; set; } = "İşleminiz tamamlanamadı. Lütfen biraz sonra tekrar deneyin.";
    /// <summary>Yalnızca beklenmeyen hatalarda gösterilir; günlükteki kayıtla eşleştirmek için.</summary>
    public string? RequestId { get; set; }
}
