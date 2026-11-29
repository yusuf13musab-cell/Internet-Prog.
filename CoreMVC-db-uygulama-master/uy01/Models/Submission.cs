namespace uy01.Models
{
    public class Submission
    {
        public int Id { get; set; }
        public string? StudentId { get; set; }
        public AppUser? Student { get; set; }

        public int? HomeworkId { get; set; }
        public Homework? Homework { get; set; }

        public string StudentName { get; set; } = "";
        public string? LessonName { get; set; }
        public string HomeworkTitle { get; set; } = "";
        public string? Note { get; set; }
        public string? FileUrl { get; set; }
        public int Status { get; set; } // 0: Beklemede, 1: Onaylandı, 2: Reddedildi
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
    }
}
