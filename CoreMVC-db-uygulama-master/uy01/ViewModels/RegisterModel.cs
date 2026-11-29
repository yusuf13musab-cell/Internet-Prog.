using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class RegisterModel
    {
        [Display(Name = "Adı Soyadı")]
        [Required(ErrorMessage = "Adı Soyadı Giriniz!")]
        public string FullName { get; set; } = "";

        [Display(Name = "Öğrenci Numarası")]
        [Required(ErrorMessage = "Öğrenci Numarası Giriniz!")]
        public string UserName { get; set; } = "";

        [Display(Name = "E-Posta")]
        [Required(ErrorMessage = "E-Posta Giriniz!")]
        [EmailAddress(ErrorMessage = "Geçerli bir E-Posta giriniz!")]
        public string Email { get; set; } = "";

        [Display(Name = "Parola")]
        [Required(ErrorMessage = "Parola Giriniz!")]
        public string Password { get; set; } = "";

        [Display(Name = "Parola Tekrar")]
        [Required(ErrorMessage = "Parola Tekrar Giriniz!")]
        [Compare("Password", ErrorMessage = "Parolalar uyuşmuyor!")]
        public string PasswordConfirm { get; set; } = "";

        [Display(Name = "Fotoğraf")]
        public IFormFile? PhotoFile { get; set; }
    }
}
