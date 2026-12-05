using Microsoft.AspNetCore.Identity;

namespace PatiTakip.Data;

// Identity hata mesajlarini Turkce gostermek icin kullaniyoruz
public class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email)
    {
        return new IdentityError
        {
            Code = nameof(DuplicateEmail),
            Description = "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var."
        };
    }

    public override IdentityError DuplicateUserName(string userName)
    {
        return new IdentityError
        {
            Code = nameof(DuplicateUserName),
            Description = "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var."
        };
    }

    public override IdentityError InvalidEmail(string? email)
    {
        return new IdentityError
        {
            Code = nameof(InvalidEmail),
            Description = "Geçerli bir e-posta adresi giriniz."
        };
    }

    public override IdentityError PasswordTooShort(int length)
    {
        return new IdentityError
        {
            Code = nameof(PasswordTooShort),
            Description = "Şifre en az " + length + " karakter olmalıdır."
        };
    }
}
