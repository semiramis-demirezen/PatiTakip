using System.ComponentModel.DataAnnotations;

namespace PatiTakip.Models
{
    public class PetOwner
    {
        public int Id { get; set; }

        // hayvan sahibinin adini ve soyadini tutuyoruz
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        public string FullName { get; set; } = string.Empty;

        // hayvan sahibinin telefon numarasini tutuyoruz
        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        // hayvan sahibinin eposta adresini tutuyoruz
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        public string? Email { get; set; }

        // hayvan sahibine ait evcil hayvanlari tutuyoruz
        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    }
}
