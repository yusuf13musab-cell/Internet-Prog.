using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NETCore.Encrypt.Extensions;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserRepository _userRepo;
        private readonly ClassroomRepository _classroomRepo;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public UserController(
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            UserRepository userRepo,
            ClassroomRepository classroomRepo,
            INotyfService notyf,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _userRepo = userRepo;
            _classroomRepo = classroomRepo;
            _notyf = notyf;
            _env = env;
            _config = config;
        }

        // Tüm kullanıcıları sınıf ve rol bilgileriyle listeler
        public async Task<IActionResult> Index()
        {
            var users = await _userRepo.GetAllWithClassroomAsync();
            var list = new List<UserModel>();

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                list.Add(new UserModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    UserName = u.UserName ?? "",
                    Email = u.Email ?? "",
                    PhotoUrl = u.PhotoUrl,
                    ClassroomId = u.ClassroomId,
                    ClassroomName = u.Classroom != null ? u.Classroom.Name : "Atanmadı",
                    Role = roles.Count > 0 ? string.Join(", ", roles) : "Rol Yok",
                    IsActive = u.IsActive
                });
        }

            return View(list);
        }

        // Yeni kullanıcı ekleme sayfası
        public async Task<IActionResult> Add()
        {
            await ListeleriYukleAsync();
            return View(new RegisterModel { Role = "Ogrenci" });
        }

        [HttpPost]
        public async Task<IActionResult> Add(RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                await ListeleriYukleAsync();
                return View(model);
            }

            if (await _userManager.FindByNameAsync(model.UserName) != null)
            {
                _notyf.Error("Girilen Öğrenci Numarası Kayıtlıdır!");
                await ListeleriYukleAsync();
                return View(model);
            }

            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                _notyf.Error("Girilen E-Posta Adresi Kayıtlıdır!");
                await ListeleriYukleAsync();
                return View(model);
            }

            string photoUrl = "no-img.png";
            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                string klasor = Path.Combine(_env.WebRootPath, "userPhotos");
                Directory.CreateDirectory(klasor);

                string dosyaAdi = Guid.NewGuid() + Path.GetExtension(model.PhotoFile.FileName);
                string tamYol = Path.Combine(klasor, dosyaAdi);

                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                await model.PhotoFile.CopyToAsync(stream);
                photoUrl = fileName;
            }

                photoUrl = dosyaAdi;
            }

            var yeniKullanici = new AppUser
            {
                FullName = model.FullName,
                UserName = model.UserName,
                Password = MD5Hash(model.Password),
                Email = model.Email,
                PhotoUrl = photoUrl,
                ClassroomId = model.ClassroomId,
                IsActive = true,
                EmailConfirmed = true,
                Created = DateTime.Now,
                Updated = DateTime.Now
            };

            var sonuc = await _userManager.CreateAsync(yeniKullanici, model.Password);
            if (!sonuc.Succeeded)
            {
                foreach (var err in sonuc.Errors)
                    ModelState.AddModelError("", err.Description);
                await ListeleriYukleAsync();
                return View(model);
            }

            string rolAdi = string.IsNullOrWhiteSpace(model.Role) ? "Ogrenci" : model.Role;
            if (await _roleManager.RoleExistsAsync(rolAdi))
                await _userManager.AddToRoleAsync(yeniKullanici, rolAdi);

            _notyf.Success("Kullanıcı Kaydı Yapılmıştır.");
            return RedirectToAction("Index");
        }

        // Kullanıcı düzenleme sayfası
        public async Task<IActionResult> Update(string id)
        {
            var user = await _userRepo.GetByStringIdAsync(id);
            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            await ListeleriYukleAsync();

            return View(new UserModel
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                ClassroomId = user.ClassroomId,
                PhotoUrl = user.PhotoUrl,
                Role = roles.Count > 0 ? roles[0] : "Ogrenci",
                IsActive = user.IsActive
            });
        }

        [HttpPost]
        public async Task<IActionResult> Update(UserModel model)
        {
            if (!ModelState.IsValid)
            {
                await ListeleriYukleAsync();
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
                return NotFound();

            var ayniMail = await _userManager.FindByEmailAsync(model.Email);
            if (ayniMail != null && ayniMail.Id != user.Id)
            {
                _notyf.Error("Bu E-Posta adresi başka bir kullanıcıya kayıtlı!");
                await ListeleriYukleAsync();
                return View(model);
            }

            // Son admini kaybetme kontrolü
            var mevcutRoller = await _userManager.GetRolesAsync(user);
            if (mevcutRoller.Contains("Admin") && model.Role != "Admin")
            {
                var adminler = await _userManager.GetUsersInRoleAsync("Admin");
                if (adminler.Count < 2)
            {
                    _notyf.Error("Sistemde En Az Bir Adet Yönetici Olması Gerekir!");
                    await ListeleriYukleAsync();
                return View(model);
            }
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.ClassroomId = model.ClassroomId;
            user.IsActive = model.IsActive;
            user.Updated = DateTime.Now;

            var sonuc = await _userManager.UpdateAsync(user);
            if (!sonuc.Succeeded)
            {
                foreach (var err in sonuc.Errors)
                    ModelState.AddModelError("", err.Description);
                await ListeleriYukleAsync();
                return View(model);
            }

            if (!mevcutRoller.Contains(model.Role) && await _roleManager.RoleExistsAsync(model.Role))
            {
                if (mevcutRoller.Count > 0)
                    await _userManager.RemoveFromRolesAsync(user, mevcutRoller);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            _notyf.Success("Kullanıcı Güncellendi.");
            return RedirectToAction("Index");
        }

        // Kullanıcı silme onay sayfası
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userRepo.GetByStringIdAsync(id);
            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            return View(new UserModel
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                Role = string.Join(", ", roles),
                ClassroomName = user.Classroom != null ? user.Classroom.Name : "Atanmadı"
            });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(UserModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
                return NotFound();

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var adminler = await _userManager.GetUsersInRoleAsync("Admin");
                if (adminler.Count < 2)
            {
                    _notyf.Error("Sistemde En Az Bir Adet Yönetici Olması Gerekir!");
                    return View(model);
                }
            }

            await _userManager.DeleteAsync(user);
            _notyf.Success("Kullanıcı Silindi.");
            return RedirectToAction("Index");
        }

        // Dropdownlar için sınıf ve rol listelerini hazırlar
        private async Task ListeleriYukleAsync()
        {
            var siniflar = await _classroomRepo.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            var sinifListesi = new List<SelectListItem>();
            foreach (var c in siniflar)
            {
                sinifListesi.Add(new SelectListItem { Text = c.Name, Value = c.Id.ToString() });
            }
            ViewBag.Classrooms = sinifListesi;

            var roller = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var rolListesi = new List<SelectListItem>();
            foreach (var r in roller)
        {
                rolListesi.Add(new SelectListItem { Text = r.Name, Value = r.Name });
            }
            ViewBag.Roles = rolListesi;
        }
    }
}
