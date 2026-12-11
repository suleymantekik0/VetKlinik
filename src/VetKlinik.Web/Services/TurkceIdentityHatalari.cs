using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Services;

/// <summary>
/// Identity'nin hata mesajlarını Türkçeleştirir. Program.cs içinde AddErrorDescriber ile kaydedilir;
/// üye kaydı ve admin'in hekim hesabı oluşturması aynı mesajları kullanır.
/// </summary>
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    private static IdentityError Hata(string kod, string mesaj) => new() { Code = kod, Description = mesaj };

    public override IdentityError DuplicateEmail(string email) =>
        Hata(nameof(DuplicateEmail), $"{email} adresiyle kayıtlı bir hesap zaten var.");

    // Kullanıcı adı olarak e-posta kullanıldığı için aynı mesaj verilir (ekranda tekrarlar ayıklanır)
    public override IdentityError DuplicateUserName(string userName) =>
        Hata(nameof(DuplicateUserName), $"{userName} adresiyle kayıtlı bir hesap zaten var.");

    public override IdentityError InvalidEmail(string? email) =>
        Hata(nameof(InvalidEmail), $"'{email}' geçerli bir e-posta adresi değil.");

    public override IdentityError InvalidUserName(string? userName) =>
        Hata(nameof(InvalidUserName), $"'{userName}' geçerli bir kullanıcı adı değil.");

    public override IdentityError PasswordTooShort(int length) =>
        Hata(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalıdır.");

    public override IdentityError PasswordMismatch() =>
        Hata(nameof(PasswordMismatch), "Şifre hatalı.");

    public override IdentityError DefaultError() =>
        Hata(nameof(DefaultError), "Beklenmeyen bir hata oluştu.");

    public override IdentityError ConcurrencyFailure() =>
        Hata(nameof(ConcurrencyFailure), "Kayıt başka biri tarafından değiştirildi, sayfayı yenileyip tekrar deneyin.");

    public override IdentityError UserAlreadyInRole(string role) =>
        Hata(nameof(UserAlreadyInRole), $"Kullanıcı zaten {role} rolünde.");
}
