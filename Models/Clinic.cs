using System.ComponentModel.DataAnnotations;

namespace PatiTakip.Models;

// klinik bilgilerini tutuyoruz
public class Clinic
{
    public int Id { get; set; }

    [Display(Name = "Klinik Adı")]
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Adres")]
    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Telefon")]
    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [RegularExpression(@"^[0-9 +()\-]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    public string Phone { get; set; } = string.Empty;

    // kliniğin çalışma saatleri (örnek: Pzt-Cuma 09:00-17:00)
    [Display(Name = "Çalışma Saatleri")]
    [StringLength(100, ErrorMessage = "Çalışma saatleri en fazla 100 karakter olabilir.")]
    public string? OpeningHours { get; set; }
}
