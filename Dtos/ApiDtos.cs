using System.ComponentModel.DataAnnotations;

namespace PatiTakip.Dtos;

// API entity yerine bu siniflari dondurur (DTO)

public class VeterinarianDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    // veterinerin verebildigi hizmetlerin adlari
    public List<string> Services { get; set; } = new();
}

public class ServiceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

// belirli bir gun ve hizmet icin musait veteriner ve saatleri
public class AvailableVeterinarianDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    // yyyy-MM-dd
    public string Date { get; set; } = string.Empty;
    // HH:mm
    public List<string> Times { get; set; } = new();
}

public class PetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public double? Weight { get; set; }
}

public class VaccinationDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateTime DateAdministered { get; set; }
    public DateTime NextDoseDate { get; set; }
}

public class PetVaccinationScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    // yapilmis asilar
    public List<VaccinationDto> History { get; set; } = new();
    // sonraki doz tarihi bugun veya sonrasi olan asilar
    public List<VaccinationDto> Upcoming { get; set; } = new();
}

public class AppointmentDto
{
    public int Id { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = string.Empty;
}

// POST /api/appointments govdesi
public class CreateAppointmentRequestDto
{
    [Required(ErrorMessage = "Hayvan numarası zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan numarası giriniz.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Veteriner numarası zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner numarası giriniz.")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet numarası zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet numarası giriniz.")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Randevu zamanı zorunludur.")]
    public DateTime? AppointmentDate { get; set; }
}

// hizmet turune gore randevu sayisi ve ciro raporu
public class ServiceReportItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    // reddedilenler haric randevu sayisi
    public int AppointmentCount { get; set; }
    // onaylanan ve tamamlanan randevularin toplam ucreti
    public decimal Revenue { get; set; }
}

public class ServiceReportDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<ServiceReportItemDto> Items { get; set; } = new();
    public int TotalAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
}

// POST /api/auth/token govdesi
public class TokenRequestDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; set; } = string.Empty;
}
