using System.ComponentModel.DataAnnotations;

namespace PatiTakip.ViewModels;

// veteriner - hizmet eslestirme formu
public class VeterinarianServiceCreateViewModel
{
    [Display(Name = "Veteriner Hekim")]
    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int? VeterinarianId { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int? ServiceId { get; set; }
}
