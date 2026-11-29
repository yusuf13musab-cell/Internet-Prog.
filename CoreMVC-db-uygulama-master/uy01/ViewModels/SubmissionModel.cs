namespace uy01.ViewModels
{
    public class SubmissionModel
    {
        public int Id { get; set; }
        public string? StudentId { get; set; }
        public int? HomeworkId { get; set; }
        public string? StudentName { get; set; }
        public string? ClassroomName { get; set; }
        public string? LessonName { get; set; }
        public string HomeworkTitle { get; set; } = "";
        public string? Note { get; set; }
        public string? FileUrl { get; set; }
        public IFormFile? File { get; set; }
        public int Status { get; set; }
        public DateTime SubmittedAt { get; set; }
    }
}
