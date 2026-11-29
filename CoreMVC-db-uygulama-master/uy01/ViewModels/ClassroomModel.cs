using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class ClassroomModel : BaseModel
    {
        [Display(Name = "Sınıf Adı")]
        [Required(ErrorMessage = "Sınıf adı giriniz!")]
        public string Name { get; set; } = "";

        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        public int StudentCount { get; set; }
    }
}
