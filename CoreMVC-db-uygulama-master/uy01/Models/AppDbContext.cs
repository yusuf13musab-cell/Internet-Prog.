using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace uy01.Models
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, string>
    {
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<Homework> Homeworks { get; set; }
        public DbSet<HomeworkAssignment> HomeworkAssignments { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<User> Users { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
            modelBuilder.Seed();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AppUser>()
                .HasOne(u => u.Classroom)
                .WithMany(c => c.Students)
                .HasForeignKey(u => u.ClassroomId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<HomeworkAssignment>()
                .HasOne(a => a.Homework)
                .WithMany(h => h.Assignments)
                .HasForeignKey(a => a.HomeworkId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HomeworkAssignment>()
                .HasOne(a => a.Student)
                .WithMany(u => u.Assignments)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HomeworkAssignment>()
                .HasOne(a => a.Classroom)
                .WithMany(c => c.Assignments)
                .HasForeignKey(a => a.ClassroomId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<HomeworkAssignment>()
                .HasIndex(a => new { a.HomeworkId, a.StudentId })
                .IsUnique();

            modelBuilder.Entity<Submission>()
                .HasOne(s => s.Student)
                .WithMany(u => u.Submissions)
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Submission>()
                .HasOne(s => s.Homework)
                .WithMany(h => h.Submissions)
                .HasForeignKey(s => s.HomeworkId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Seed();
        }
    }
}
