using uy01.Models;

namespace uy01.Repositories
{
    public class LessonRepository : GenericRepository<Lesson>
    {
        public LessonRepository(AppDbContext context) : base(context)
        {
        }
    }
}
