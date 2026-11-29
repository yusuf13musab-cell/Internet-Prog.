using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using uy01.Models;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly INotyfService _notyf;

        public RoleController(
            RoleManager<AppRole> roleManager,
            UserManager<AppUser> userManager,
            INotyfService notyf)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _notyf = notyf;
        }

        // Rolleri ve her roldeki kullanıcı sayısını listeler
        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var list = new List<RoleModel>();

            foreach (var role in roles)
            {
                var users = await _userManager.GetUsersInRoleAsync(role.Name!);
                list.Add(new RoleModel
                {
                    Id = role.Id,
                    Name = role.Name ?? "",
                    Description = role.Description,
                    UserCount = users.Count
                });
            }

            return View(list);
        }

        public IActionResult Add()
        {
            return View(new RoleModel());
        }

        [HttpPost]
        public async Task<IActionResult> Add(RoleModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string rolAdi = model.Name.Trim();
            if (await _roleManager.RoleExistsAsync(rolAdi))
            {
                _notyf.Error("Bu rol adı zaten kayıtlıdır!");
                return View(model);
            }

            var yeniRol = new AppRole
            {
                Name = rolAdi,
                Description = model.Description
            };

            var result = await _roleManager.CreateAsync(yeniRol);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                    ModelState.AddModelError("", err.Description);
                return View(model);
            }

            _notyf.Success("Rol eklendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            return View(new RoleModel
            {
                Id = role.Id,
                Name = role.Name ?? "",
                Description = role.Description
            });
        }

        [HttpPost]
        public async Task<IActionResult> Update(RoleModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var role = await _roleManager.FindByIdAsync(model.Id ?? "");
            if (role == null)
                return NotFound();

            string rolAdi = model.Name.Trim();
            if (role.Name == "Admin" && rolAdi != "Admin")
            {
                _notyf.Error("Admin rolünün adı değiştirilemez!");
                return View(model);
            }

            role.Name = rolAdi;
            role.Description = model.Description;

            var result = await _roleManager.UpdateAsync(role);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                    ModelState.AddModelError("", err.Description);
                return View(model);
            }

            _notyf.Success("Rol güncellendi.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
            {
                _notyf.Error("Rol bulunamadı.");
                return RedirectToAction("Index");
            }

            if (role.Name == "Admin" || role.Name == "Ogrenci")
            {
                _notyf.Error("Temel sistem rolleri (Admin / Ogrenci) silinemez!");
                return RedirectToAction("Index");
            }

            var result = await _roleManager.DeleteAsync(role);
            if (result.Succeeded)
                _notyf.Success("Rol silindi.");
            else
                _notyf.Error("Rol silinirken hata oluştu.");

            return RedirectToAction("Index");
        }

        // Kullanıcıya rol atama sayfası
        public async Task<IActionResult> Assign(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var tumRoller = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var kullaniciRolleri = await _userManager.GetRolesAsync(user);

            var model = new UserRoleAssignModel
            {
                UserId = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Roles = new List<RoleCheckboxItem>()
            };

            foreach (var r in tumRoller)
            {
                model.Roles.Add(new RoleCheckboxItem
                {
                    RoleName = r.Name ?? "",
                    Description = r.Description,
                    Selected = kullaniciRolleri.Contains(r.Name ?? "")
                });
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Assign(UserRoleAssignModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null)
                return NotFound();

            var mevcutRoller = await _userManager.GetRolesAsync(user);
            var secilenRoller = new List<string>();

            foreach (var r in model.Roles)
            {
                if (r.Selected)
                    secilenRoller.Add(r.RoleName);
            }

            if (secilenRoller.Count == 0)
            {
                _notyf.Error("Kullanıcıya en az bir rol seçilmelidir!");
                return View(model);
            }

            // Sistemde en az 1 Admin kalması için kontrol
            if (mevcutRoller.Contains("Admin") && !secilenRoller.Contains("Admin"))
            {
                var adminler = await _userManager.GetUsersInRoleAsync("Admin");
                if (adminler.Count < 2)
                {
                    _notyf.Error("Sistemde en az bir Admin kullanıcı kalmalıdır!");
                    return View(model);
                }
            }

            // Önce eski rolleri kaldırıp sonra seçilenleri ekle
            if (mevcutRoller.Count > 0)
                await _userManager.RemoveFromRolesAsync(user, mevcutRoller);

            await _userManager.AddToRolesAsync(user, secilenRoller);

            _notyf.Success(user.FullName + " kullanıcısının rolleri güncellendi.");
            return RedirectToAction("Index", "User");
        }
    }
}
