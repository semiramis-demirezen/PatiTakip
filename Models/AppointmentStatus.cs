namespace PatiTakip.Models;

// randevu durumlarini tek yerde tutuyoruz
public static class AppointmentStatus
{
    public const string Pending = "Bekliyor";
    public const string Approved = "Onaylandı";
    public const string Rejected = "Reddedildi";
    public const string Completed = "Tamamlandı";
}
