
using System;
using System.ComponentModel.DataAnnotations;

namespace PatiTakip.Models
{
    public class VeterinarianWorkingHour
    {
        public int Id { get; set; }

        // calisma saatinin ait oldugu veterineri tutuyoruz
        [Range(1, int.MaxValue, ErrorMessage = "Veteriner hekim seçilmelidir.")]
        public int VeterinarianId { get; set; }

        // haftanin gununu sayisal olarak tutuyoruz
        [Range(1, 7, ErrorMessage = "Geçerli bir gün seçilmelidir.")]
        public int WeekDay { get; set; }

        // veterinerin mesai baslangic saatini tutuyoruz
        public TimeOnly StartTime { get; set; }

        // veterinerin mesai bitis saatini tutuyoruz
        public TimeOnly EndTime { get; set; }

        // calisma saatinin ait oldugu veteriner bilgisi
        public Veterinarian Veterinarian { get; set; } = null!;
    }
}

