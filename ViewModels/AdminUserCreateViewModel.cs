using System.ComponentModel.DataAnnotations;

namespace PatiTakip.ViewModels;

// admin panelinde yeni kullanici olusturma formu
public class AdminUserCreateViewModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Telefon")]
    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [RegularExpression(@"^[0-9 +()\-]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Şifre")]
    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    // Veteriner veya Uye
    [Display(Name = "Rol")]
    [Required(ErrorMessage = "Rol seçimi zorunludur.")]
    public string Role { get; set; } = "Veteriner";

    // veteriner hesabi icin sistemde tanimli hekim
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinarianId { get; set; }
}
