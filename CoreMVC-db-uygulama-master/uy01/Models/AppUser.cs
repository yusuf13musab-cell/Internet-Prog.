using Microsoft.AspNetCore.Identity;

namespace uy01.Models
{
    public class AppUser : IdentityUser
    {
        public string FullName { get; set; } = "";
        public string PhotoUrl { get; set; } = "no-img.png";
        public bool IsActive { get; set; } = true;
        public DateTime Created { get; set; } = DateTime.Now;
        public DateTime Updated { get; set; } = DateTime.Now;

        public int? ClassroomId { get; set; }
        public Classroom? Classroom { get; set; }

        public ICollection<HomeworkAssignment> Assignments { get; set; } = new List<HomeworkAssignment>();
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}
