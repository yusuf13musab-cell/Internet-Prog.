using Microsoft.EntityFrameworkCore;

namespace uy01.Models
{
    public static class SeedData
    {
        public static void Seed(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Lesson>().HasData(
                new Lesson() { Id = 1, Name = "İnternet Programcılığı", Code = "BLM101", IsActive = true, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) },
                new Lesson() { Id = 2, Name = "Veri Tabanı", Code = "BLM102", IsActive = true, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) },
                new Lesson() { Id = 3, Name = "Nesne Tabanlı Programlama", Code = "BLM103", IsActive = true, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) }
            );

            modelBuilder.Entity<Homework>().HasData(
                new Homework() { Id = 1, Title = "MVC Proje Ödevi", Description = "Core MVC ile proje hazırlama", DueDate = new DateTime(2026, 12, 15), LessonId = 1, IsActive = true, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) },
                new Homework() { Id = 2, Title = "SQL Sorgu Ödevi", Description = "Temel SQL sorguları yazılacak", DueDate = new DateTime(2026, 12, 20), LessonId = 2, IsActive = true, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) },
                new Homework() { Id = 3, Title = "Class Yapısı Ödevi", Description = "C# sınıf ve kalıtım örneği", DueDate = new DateTime(2026, 12, 25), LessonId = 3, IsActive = false, Created = new DateTime(2026, 10, 1), Updated = new DateTime(2026, 10, 1) }
            );

            modelBuilder.Entity<User>().HasData(
                new User()
                {
                    Id = 1,
                    FullName = "Sistem Yöneticisi",
                    UserName = "admin",
                    Email = "admin@odevportal.com",
                    Password = "95DEF92913054D8413CD9779FA38AB05",
                    Role = "Admin",
                    PhotoUrl = "no-img.png",
                    IsActive = true,
                    Created = new DateTime(2026, 10, 1),
                    Updated = new DateTime(2026, 10, 1)
                }
            );
        }
    }
}
