
using System;
using System.ComponentModel.DataAnnotations;

namespace PatiTakip.ViewModels
{
    public class VeterinarianWorkingHourCreateViewModel
    {
        // calisma saatinin ait oldugu veterineri seciyoruz
        [Required(ErrorMessage = "Veteriner hekim seçilmelidir.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
        public int? VeterinarianId { get; set; }

        // haftanin gununu seciyoruz
        [Required(ErrorMessage = "Gün seçilmelidir.")]
        [Range(1, 7, ErrorMessage = "Geçerli bir gün seçiniz.")]
        public int? WeekDay { get; set; }

        // mesai baslangic saatini aliyoruz
        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        public TimeOnly? StartTime { get; set; }

        // mesai bitis saatini aliyoruz
        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        public TimeOnly? EndTime { get; set; }
    }
}
