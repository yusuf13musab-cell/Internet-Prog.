namespace uy01.Models
{
    public class HomeworkAssignment : BaseEntity
    {
        public int HomeworkId { get; set; }
        public Homework Homework { get; set; } = null!;

        public string StudentId { get; set; } = "";
        public AppUser Student { get; set; } = null!;

        public int? ClassroomId { get; set; }
        public Classroom? Classroom { get; set; }

        public DateTime AssignedDate { get; set; } = DateTime.Now;
        public DateTime? CustomDueDate { get; set; }
        public string? Note { get; set; }
        public bool IsCompleted { get; set; }
    }
}
