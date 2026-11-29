using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class ProfileModel
    {
        [Display(Name = "Adı Soyadı")]
        [Required(ErrorMessage = "Adı Soyadı Giriniz!")]
        public string FullName { get; set; } = "";

        [Display(Name = "Öğrenci Numarası")]
        public string? UserName { get; set; }

        [Display(Name = "E-Posta")]
        [Required(ErrorMessage = "E-Posta Giriniz!")]
        [EmailAddress(ErrorMessage = "Geçerli bir E-Posta giriniz!")]
        public string Email { get; set; } = "";

        [Display(Name = "Sınıf")]
        public int? ClassroomId { get; set; }
        public string? ClassroomName { get; set; }

        public string? PhotoUrl { get; set; }

        [Display(Name = "Profil Fotoğrafı")]
        public IFormFile? PhotoFile { get; set; }
    }
}
