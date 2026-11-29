namespace uy01.Models
{
    public class Lesson : BaseEntity
    {
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public ICollection<Homework> Homeworks { get; set; } = new List<Homework>();
    }
}
