using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace uy01.Models
{
    public static class SeedData
    {
        public static void Seed(this ModelBuilder modelBuilder)
        {
            var seedDate = new DateTime(2026, 10, 1);

            modelBuilder.Entity<Classroom>().HasData(
                new Classroom { Id = 1, Name = "1. Sınıf - A Şubesi", Description = "Bilgisayar Programcılığı 1-A", IsActive = true, Created = seedDate, Updated = seedDate },
                new Classroom { Id = 2, Name = "2. Sınıf - A Şubesi", Description = "Bilgisayar Programcılığı 2-A", IsActive = true, Created = seedDate, Updated = seedDate },
                new Classroom { Id = 3, Name = "2. Sınıf - B Şubesi", Description = "Bilgisayar Programcılığı 2-B", IsActive = true, Created = seedDate, Updated = seedDate }
            );

            modelBuilder.Entity<Lesson>().HasData(
                new Lesson { Id = 1, Name = "İnternet Programcılığı", Code = "BLM101", IsActive = true, Created = seedDate, Updated = seedDate },
                new Lesson { Id = 2, Name = "Veri Tabanı", Code = "BLM102", IsActive = true, Created = seedDate, Updated = seedDate },
                new Lesson { Id = 3, Name = "Nesne Tabanlı Programlama", Code = "BLM103", IsActive = true, Created = seedDate, Updated = seedDate }
            );

            modelBuilder.Entity<Homework>().HasData(
                new Homework { Id = 1, Title = "MVC Proje Ödevi", Description = "Core MVC ile kapsamlı ödev dağıtım portalı hazırlama", DueDate = new DateTime(2026, 12, 30), LessonId = 1, IsActive = true, Created = seedDate, Updated = seedDate },
                new Homework { Id = 2, Title = "SQL Sorgu Ödevi", Description = "Temel ve ileri düzey SQL sorguları yazılacak", DueDate = new DateTime(2026, 12, 28), LessonId = 2, IsActive = true, Created = seedDate, Updated = seedDate },
                new Homework { Id = 3, Title = "Class Yapısı Ödevi", Description = "C# sınıf, kalıtım ve çok biçimlilik örneği", DueDate = new DateTime(2027, 1, 5), LessonId = 3, IsActive = true, Created = seedDate, Updated = seedDate }
            );
        }

        public static async Task InitializeIdentityAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            await context.Database.MigrateAsync();

            var roles = new (string Name, string Description)[]
            {
                ("Admin", "Sistem Yöneticisi - Tüm yönetim paneline erişim"),
                ("Ogrenci", "Öğrenci - Kendisine atanan ödevleri görüntüler ve teslim eder")
            };

            foreach (var (name, desc) in roles)
            {
                if (!await roleManager.RoleExistsAsync(name))
                {
                    await roleManager.CreateAsync(new AppRole { Name = name, Description = desc });
                }
            }

            // Varsayılan Admin
            var adminUser = await userManager.FindByNameAsync("admin");
            if (adminUser == null)
            {
                adminUser = new AppUser
                {
                    UserName = "admin",
                    Email = "admin@odevportal.com",
                    FullName = "Sistem Yöneticisi",
                    PhotoUrl = "no-img.png",
                    IsActive = true,
                    EmailConfirmed = true,
                    Created = DateTime.Now,
                    Updated = DateTime.Now
                };
                var res = await userManager.CreateAsync(adminUser, "Admin123!");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Örnek Öğrenci 1
            var student1 = await userManager.FindByNameAsync("2026001");
            if (student1 == null)
            {
                student1 = new AppUser
                {
                    UserName = "2026001",
                    Email = "ahmet@odevportal.com",
                    FullName = "Ahmet Yılmaz",
                    PhotoUrl = "no-img.png",
                    ClassroomId = 1,
                    IsActive = true,
                    EmailConfirmed = true,
                    Created = DateTime.Now,
                    Updated = DateTime.Now
                };
                var res = await userManager.CreateAsync(student1, "Ogrenci123!");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(student1, "Ogrenci");
                }
            }

            // Örnek Öğrenci 2
            var student2 = await userManager.FindByNameAsync("2026002");
            if (student2 == null)
            {
                student2 = new AppUser
                {
                    UserName = "2026002",
                    Email = "ayse@odevportal.com",
                    FullName = "Ayşe Demir",
                    PhotoUrl = "no-img.png",
                    ClassroomId = 2,
                    IsActive = true,
                    EmailConfirmed = true,
                    Created = DateTime.Now,
                    Updated = DateTime.Now
                };
                var res = await userManager.CreateAsync(student2, "Ogrenci123!");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(student2, "Ogrenci");
                }
            }

            // Örnek Ödev Atamaları
            if (!await context.HomeworkAssignments.AnyAsync() && student1 != null && student2 != null)
            {
                var now = DateTime.Now;
                context.HomeworkAssignments.AddRange(
                    new HomeworkAssignment
                    {
                        HomeworkId = 1,
                        StudentId = student1.Id,
                        ClassroomId = student1.ClassroomId,
                        AssignedDate = now,
                        Note = "Final sunumu için hazırlayınız.",
                        IsActive = true,
                        Created = now,
                        Updated = now
                    },
                    new HomeworkAssignment
                    {
                        HomeworkId = 2,
                        StudentId = student2.Id,
                        ClassroomId = student2.ClassroomId,
                        AssignedDate = now,
                        Note = "JOIN sorgularını eksiksiz ekleyiniz.",
                        IsActive = true,
                        Created = now,
                        Updated = now
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
