using System.Diagnostics;
using System.Security.Claims;
using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETCore.Encrypt.Extensions;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    public class HomeController : Controller
    {
        private readonly IConfiguration _config;
        private readonly UserRepository _userRepo;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _env;

        public HomeController(
            IConfiguration config,
            UserRepository userRepo,
            INotyfService notyf,
            IWebHostEnvironment env)
        {
            _config = config;
            _userRepo = userRepo;
            _notyf = notyf;
            _env = env;
        }

        public IActionResult AccessDenied() => View();
        public IActionResult Login() => View();
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var hashedPass = MD5Hash(model.Password);
            var user = await _userRepo
                .Where(x => x.UserName == model.UserName && x.Password == hashedPass)
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _notyf.Error("Öğrenci Numarası veya Parola Geçersizdir!");
                return View(model);
            }

            await SignInAsync(user, model.KeepMe);
            return RedirectToAction("Index", "Admin");
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (await _userRepo.Where(x => x.UserName == model.UserName).AnyAsync())
            {
                _notyf.Error("Girilen Öğrenci Numarası Kayıtlıdır!");
                return View(model);
            }

            if (await _userRepo.Where(x => x.Email == model.Email).AnyAsync())
            {
                _notyf.Error("Girilen E-Posta Adresi Kayıtlıdır!");
                return View(model);
            }

            var now = DateTime.Now;
            var user = new User
            {
                FullName = model.FullName,
                UserName = model.UserName,
                Email = model.Email,
                Password = MD5Hash(model.Password),
                PhotoUrl = "no-img.png",
                Role = "Uye",
                IsActive = true,
                Created = now,
                Updated = now
            };

            await _userRepo.AddAsync(user);
            _notyf.Success("Üye Kaydı Yapılmıştır. Oturum Açınız.");
            return RedirectToAction("Login");
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null)
                return RedirectToAction("Login");

            return View(new ProfileModel
            {
                FullName = user.FullName,
                UserName = user.UserName,
                Email = user.Email,
                PhotoUrl = user.PhotoUrl
            });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(ProfileModel model)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                model.UserName = user.UserName;
                model.PhotoUrl = user.PhotoUrl;
                return View(model);
            }

            if (await _userRepo.Where(x => x.Email == model.Email && x.Id != user.Id).AnyAsync())
            {
                _notyf.Error("Bu E-Posta adresi başka bir kullanıcıya kayıtlı!");
                model.UserName = user.UserName;
                model.PhotoUrl = user.PhotoUrl;
                return View(model);
            }

            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                var folder = Path.Combine(_env.WebRootPath, "userPhotos");
                Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid() + Path.GetExtension(model.PhotoFile.FileName);
                var path = Path.Combine(folder, fileName);
                using var stream = new FileStream(path, FileMode.Create);
                await model.PhotoFile.CopyToAsync(stream);
                user.PhotoUrl = fileName;
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Updated = DateTime.Now;
            await _userRepo.UpdateAsync(user);

            // Üst bardaki ad ve fotoğrafın hemen güncellenmesi için cookie yenilenir
            await SignInAsync(user, false);

            _notyf.Success("Profiliniz güncellenmiştir.");
            return RedirectToAction("Profile");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        private async Task SignInAsync(User user, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("UserName", user.UserName),
                new Claim("PhotoUrl", user.PhotoUrl),
                new Claim("Email", user.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var props = new AuthenticationProperties { AllowRefresh = true, IsPersistent = isPersistent };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
        }

        private string MD5Hash(string pass)
        {
            var salt = _config.GetValue<string>("AppSettings:MD5Salt");
            return (pass + salt).MD5();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
