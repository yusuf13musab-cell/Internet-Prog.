using Microsoft.EntityFrameworkCore;
using uy01.Models;

namespace uy01.Repositories
{
    public class ClassroomRepository : GenericRepository<Classroom>
    {
        public ClassroomRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<Classroom>> GetAllWithStudentsAsync()
        {
            return await _context.Classrooms
                .Include(c => c.Students)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<Classroom?> GetByIdWithStudentsAsync(int id)
        {
            return await _context.Classrooms
                .Include(c => c.Students)
                .FirstOrDefaultAsync(c => c.Id == id);
        }
    }
}
