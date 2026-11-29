using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        private readonly UserRepository _userRepo;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public UserController(
            UserRepository userRepo,
            IMapper mapper,
            INotyfService notyf,
            IWebHostEnvironment env,
            IConfiguration config)
        {
            _userRepo = userRepo;
            _mapper = mapper;
            _notyf = notyf;
            _env = env;
            _config = config;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userRepo.GetAllAsync();
            return View(_mapper.Map<List<UserModel>>(users));
        }

        public IActionResult Add() => View();

        [HttpPost]
        public async Task<IActionResult> Add(RegisterModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (await _userRepo.Where(s => s.UserName == model.UserName).AnyAsync())
            {
                _notyf.Error("Girilen Öğrenci Numarası Kayıtlıdır!");
                return View(model);
            }

            if (await _userRepo.Where(s => s.Email == model.Email).AnyAsync())
            {
                _notyf.Error("Girilen E-Posta Adresi Kayıtlıdır!");
                return View(model);
            }

            var photoUrl = "no-img.png";
            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                var folder = Path.Combine(_env.WebRootPath, "userPhotos");
                Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid() + Path.GetExtension(model.PhotoFile.FileName);
                var path = Path.Combine(folder, fileName);
                using var stream = new FileStream(path, FileMode.Create);
                await model.PhotoFile.CopyToAsync(stream);
                photoUrl = fileName;
            }

            var now = DateTime.Now;
            var user = new User
            {
                FullName = model.FullName,
                UserName = model.UserName,
                Password = MD5Hash(model.Password),
                Email = model.Email,
                PhotoUrl = photoUrl,
                Role = "Uye",
                IsActive = true,
                Created = now,
                Updated = now
            };

            await _userRepo.AddAsync(user);
            _notyf.Success("Üye Kaydı Yapılmıştır.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(int id)
        {
            var user = await _userRepo.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            return View(_mapper.Map<UserModel>(user));
        }

        [HttpPost]
        public async Task<IActionResult> Update(UserModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userRepo.GetByIdAsync(model.Id);
            if (user == null)
                return NotFound();

            if (await _userRepo.Where(s => s.Email == model.Email && s.Id != user.Id).AnyAsync())
            {
                _notyf.Error("Bu E-Posta adresi başka bir kullanıcıya kayıtlı!");
                return View(model);
            }

            if (model.Role == "Uye" && user.Role == "Admin" && await _userRepo.Where(s => s.Role == "Admin").CountAsync() < 2)
            {
                _notyf.Error("Sistemde En Az Bir Adet Yönetici Üye Olması Gerekir!");
                return View(model);
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Role = model.Role;
            user.Updated = DateTime.Now;

            await _userRepo.UpdateAsync(user);
            _notyf.Success("Kullanıcı Güncellendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userRepo.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            return View(_mapper.Map<UserModel>(user));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(UserModel model)
        {
            var user = await _userRepo.GetByIdAsync(model.Id);
            if (user == null)
                return NotFound();

            if (user.Role == "Admin" && await _userRepo.Where(s => s.Role == "Admin").CountAsync() < 2)
            {
                _notyf.Error("Sistemde En Az Bir Adet Yönetici Üye Olması Gerekir!");
                return View(_mapper.Map<UserModel>(user));
            }

            await _userRepo.DeleteAsync(model.Id);
            _notyf.Success("Kullanıcı Silindi.");
            return RedirectToAction("Index");
        }

        private string MD5Hash(string pass)
        {
            var salt = _config.GetValue<string>("AppSettings:MD5Salt");
            return (pass + salt).MD5();
        }
    }
}
