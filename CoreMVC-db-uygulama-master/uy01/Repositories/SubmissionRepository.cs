using Microsoft.EntityFrameworkCore;
using uy01.Models;

namespace uy01.Repositories
{
    public class SubmissionRepository : GenericRepository<Submission>
    {
        public SubmissionRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<Submission>> GetByStudentIdAsync(string studentId)
        {
            return await _context.Submissions
                .Include(s => s.Homework)
                    .ThenInclude(h => h!.Lesson)
                .Where(s => s.StudentId == studentId)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();
        }

        public async Task<List<Submission>> GetAllOrderedAsync()
        {
            return await _context.Submissions
                .Include(s => s.Student)
                    .ThenInclude(u => u!.Classroom)
                .Include(s => s.Homework)
                    .ThenInclude(h => h!.Lesson)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();
        }
    }
}
