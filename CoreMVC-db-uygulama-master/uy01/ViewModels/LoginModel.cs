using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class LoginModel
    {
        [Display(Name = "Öğrenci Numarası")]
        [Required(ErrorMessage = "Öğrenci Numarası Giriniz!")]
        public string UserName { get; set; } = "";

        [Display(Name = "Parola")]
        [Required(ErrorMessage = "Parola Giriniz!")]
        public string Password { get; set; } = "";

        [Display(Name = "Beni Hatırla")]
        public bool KeepMe { get; set; }
    }
}
