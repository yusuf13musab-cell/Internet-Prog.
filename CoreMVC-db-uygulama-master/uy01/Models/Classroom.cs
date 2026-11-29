namespace uy01.Models
{
    public class Classroom : BaseEntity
    {
        public string Name { get; set; } = "";
        public string? Description { get; set; }

        public ICollection<AppUser> Students { get; set; } = new List<AppUser>();
        public ICollection<HomeworkAssignment> Assignments { get; set; } = new List<HomeworkAssignment>();
    }
}
