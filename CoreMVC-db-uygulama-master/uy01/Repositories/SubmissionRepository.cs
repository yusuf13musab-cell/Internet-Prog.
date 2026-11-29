using uy01.Models;

namespace uy01.Repositories
{
    public class SubmissionRepository : GenericRepository<Submission>
    {
        public SubmissionRepository(AppDbContext context) : base(context)
        {
        }
    }
}
