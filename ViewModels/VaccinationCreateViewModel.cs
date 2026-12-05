
using System.ComponentModel.DataAnnotations;

namespace PatiTakip.ViewModels;

// asi ekleme formundaki bilgileri tutuyoruz
public class VaccinationCreateViewModel : IValidatableObject
{
    // asinin hangi hayvana ait oldugunu belirtiyoruz
    [Display(Name = "Evcil Hayvan")]
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int? PetId { get; set; }

    // asi adini kontrol ediyoruz
    [Display(Name = "Aşı Adı")]
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string VaccineName { get; set; } = string.Empty;

    // asinin yapildigi tarihi aliyoruz
    [Display(Name = "Aşının Yapıldığı Tarih")]
    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime? DateAdministered { get; set; }

    // bir sonraki doz tarihini aliyoruz
    [Display(Name = "Sonraki Doz Tarihi")]
    [Required(ErrorMessage = "Sonraki doz tarihi zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime? NextDoseDate { get; set; }

    // asi tarihlerinin dogrulugunu kontrol ediyoruz
    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        DateTime today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")).Date;

        if (DateAdministered.HasValue &&
            DateAdministered.Value.Date > today)
        {
            yield return new ValidationResult(
                "Aşının yapıldığı tarih gelecekte olamaz.",
                new[] { nameof(DateAdministered) });
        }

        if (DateAdministered.HasValue && NextDoseDate.HasValue &&
            NextDoseDate.Value.Date < DateAdministered.Value.Date)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi uygulama tarihinden önce olamaz.",
                new[] { nameof(NextDoseDate) });
        }
    }

}
