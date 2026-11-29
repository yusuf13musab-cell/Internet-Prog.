using Microsoft.EntityFrameworkCore;
using uy01.Models;

namespace uy01.Repositories
{
    public class HomeworkAssignmentRepository : GenericRepository<HomeworkAssignment>
    {
        public HomeworkAssignmentRepository(AppDbContext context) : base(context)
        {
        }

        public IQueryable<HomeworkAssignment> QueryWithDetails()
        {
            return _context.HomeworkAssignments
                .Include(a => a.Homework)
                    .ThenInclude(h => h.Lesson)
                .Include(a => a.Student)
                    .ThenInclude(s => s.Classroom)
                .Include(a => a.Classroom);
        }

        public async Task<List<HomeworkAssignment>> GetAllWithDetailsAsync()
        {
            return await QueryWithDetails()
                .OrderByDescending(a => a.AssignedDate)
                .ToListAsync();
        }

        public async Task<List<HomeworkAssignment>> GetByStudentIdAsync(string studentId)
        {
            return await QueryWithDetails()
                .Where(a => a.StudentId == studentId && a.IsActive)
                .OrderBy(a => a.CustomDueDate ?? a.Homework.DueDate)
                .ToListAsync();
        }

        public async Task<bool> ExistsAsync(int homeworkId, string studentId)
        {
            return await _context.HomeworkAssignments
                .AnyAsync(a => a.HomeworkId == homeworkId && a.StudentId == studentId);
        }
    }
}
