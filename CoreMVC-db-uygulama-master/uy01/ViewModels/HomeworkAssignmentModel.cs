using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class HomeworkAssignmentListItem
    {
        public int Id { get; set; }
        public int HomeworkId { get; set; }
        public string HomeworkTitle { get; set; } = "";
        public int LessonId { get; set; }
        public string LessonName { get; set; } = "";
        public string LessonCode { get; set; } = "";
        public string StudentId { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string StudentNumber { get; set; } = "";
        public int? ClassroomId { get; set; }
        public string ClassroomName { get; set; } = "Sınıfsız";
        public DateTime AssignedDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? CustomDueDate { get; set; }
        public string? Note { get; set; }
        public bool IsCompleted { get; set; }
        public int? SubmissionStatus { get; set; }
        public string? SubmissionFileUrl { get; set; }
    }

    public class AssignToClassroomModel
    {
        [Display(Name = "Sınıf")]
        [Required(ErrorMessage = "Sınıf seçiniz!")]
        public int ClassroomId { get; set; }

        [Display(Name = "Ders")]
        [Required(ErrorMessage = "Ders seçiniz!")]
        public int LessonId { get; set; }

        [Display(Name = "Ödev")]
        [Required(ErrorMessage = "Ödev seçiniz!")]
        public int HomeworkId { get; set; }

        [Display(Name = "Özel Son Teslim Tarihi (Opsiyonel)")]
        public DateTime? CustomDueDate { get; set; }

        [Display(Name = "Yönetici Notu")]
        public string? Note { get; set; }
    }

    public class AssignToStudentsModel
    {
        [Display(Name = "Ders")]
        [Required(ErrorMessage = "Ders seçiniz!")]
        public int LessonId { get; set; }

        [Display(Name = "Ödev")]
        [Required(ErrorMessage = "Ödev seçiniz!")]
        public int HomeworkId { get; set; }

        [Display(Name = "Öğrenciler")]
        [Required(ErrorMessage = "En az bir öğrenci seçiniz!")]
        public List<string> StudentIds { get; set; } = new();

        [Display(Name = "Özel Son Teslim Tarihi (Opsiyonel)")]
        public DateTime? CustomDueDate { get; set; }

        [Display(Name = "Yönetici Notu")]
        public string? Note { get; set; }
    }
}
