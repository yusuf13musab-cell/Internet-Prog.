using Microsoft.EntityFrameworkCore;
using uy01.Models;

namespace uy01.Repositories
{
    public class HomeworkRepository : GenericRepository<Homework>
    {
        public HomeworkRepository(AppDbContext context) : base(context)
        {
        }

        // Ödevleri bağlı oldukları Ders (Lesson) bilgisiyle birlikte getirir
        public async Task<List<Homework>> GetAllWithLessonAsync()
        {
            return await _context.Homeworks.Include(x => x.Lesson).ToListAsync();
        }
    }
}
