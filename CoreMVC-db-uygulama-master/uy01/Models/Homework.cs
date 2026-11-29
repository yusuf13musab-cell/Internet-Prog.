namespace uy01.Models
{
    public class Homework : BaseEntity
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime DueDate { get; set; }
        public int LessonId { get; set; }
        public Lesson Lesson { get; set; } = null!;
    }
}
