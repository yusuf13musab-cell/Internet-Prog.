using Microsoft.EntityFrameworkCore;
using uy01.Models;

namespace uy01.Repositories
{
    public class UserRepository : GenericRepository<AppUser>
    {
        public UserRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<AppUser>> GetAllWithClassroomAsync()
        {
            return await _context.Users
                .Include(u => u.Classroom)
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<AppUser?> GetByStringIdAsync(string id)
        {
            return await _context.Users
                .Include(u => u.Classroom)
                .FirstOrDefaultAsync(u => u.Id == id);
        }
    }
}
