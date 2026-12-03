using System.ComponentModel.DataAnnotations;

namespace PatiTakip.ViewModels;

public class VeterinarianServiceCreateViewModel
{
    [Required(ErrorMessage = "Veteriner seçilmelidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet seçilmelidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int? ServiceId { get; set; }
}
