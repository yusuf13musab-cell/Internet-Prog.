using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class LessonModel : BaseModel
    {
        [Display(Name = "Ders Adı")]
        [Required(ErrorMessage = "Ders Adı Giriniz!")]
        public string Name { get; set; } = "";

        [Display(Name = "Ders Kodu")]
        [Required(ErrorMessage = "Ders Kodu Giriniz!")]
        public string Code { get; set; } = "";
    }
}
