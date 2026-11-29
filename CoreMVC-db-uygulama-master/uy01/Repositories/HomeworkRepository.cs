using uy01.Models;

namespace uy01.Repositories
{
    public class HomeworkRepository : GenericRepository<Homework>
    {
        public HomeworkRepository(AppDbContext context) : base(context)
        {
        }
    }
}
