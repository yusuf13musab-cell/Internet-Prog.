namespace uy01.Models
{
    public class Submission
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = "";
        public string? LessonName { get; set; }
        public string HomeworkTitle { get; set; } = "";
        public string? Note { get; set; }
        public string? FileUrl { get; set; }
        public int Status { get; set; }
    }
}
