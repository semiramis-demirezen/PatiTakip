namespace PatiTakip.Models;

// hangi veterinerin hangi hizmeti verebildigini tutuyoruz
public class VeterinarianService
{
    public int Id { get; set; }

    // hizmeti veren veteriner
    public int VeterinarianId { get; set; }

    // veterinerin verebildigi hizmet
    public int ServiceId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    public Service Service { get; set; } = null!;
}
