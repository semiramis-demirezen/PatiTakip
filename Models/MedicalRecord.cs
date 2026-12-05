using System.ComponentModel.DataAnnotations;

namespace PatiTakip.Models;

// tamamlanan randevu icin veterinerin girdigi muayene notu
public class MedicalRecord
{
    public int Id { get; set; }

    // notun ait oldugu randevu (her randevu icin tek not)
    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string Notes { get; set; } = string.Empty;

    // notun yazildigi zaman
    public DateTime CreatedAt { get; set; }
}
