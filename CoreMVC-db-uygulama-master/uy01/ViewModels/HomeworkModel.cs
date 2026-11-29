using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class HomeworkModel : BaseModel
    {
        [Display(Name = "Ödev Başlığı")]
        [Required(ErrorMessage = "Ödev Başlığı Giriniz!")]
        public string Title { get; set; } = "";

        [Display(Name = "Açıklama")]
        [Required(ErrorMessage = "Açıklama Giriniz!")]
        public string Description { get; set; } = "";

        [Display(Name = "Son Teslim Tarihi")]
        [Required(ErrorMessage = "Son Teslim Tarihi Giriniz!")]
        public DateTime DueDate { get; set; }

        [Display(Name = "Ders")]
        public int LessonId { get; set; }

        public string? LessonName { get; set; }
    }
}
