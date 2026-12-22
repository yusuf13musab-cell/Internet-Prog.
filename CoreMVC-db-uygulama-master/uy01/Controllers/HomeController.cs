using System.Diagnostics;
using System.Security.Claims;
using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using uy01.Hubs;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly ClassroomRepository _classroomRepo;
        private readonly LessonRepository _lessonRepo;
        private readonly HomeworkRepository _homeworkRepo;
        private readonly HomeworkAssignmentRepository _assignmentRepo;
        private readonly SubmissionRepository _submissionRepo;
        private readonly UserRepository _userRepo;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<PortalHub> _hubContext;

        public HomeController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            ClassroomRepository classroomRepo,
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            HomeworkAssignmentRepository assignmentRepo,
            SubmissionRepository submissionRepo,
            UserRepository userRepo,
            INotyfService notyf,
            IWebHostEnvironment env,
            IHubContext<PortalHub> hubContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _classroomRepo = classroomRepo;
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _assignmentRepo = assignmentRepo;
            _submissionRepo = submissionRepo;
            _userRepo = userRepo;
            _notyf = notyf;
            _env = env;
            _hubContext = hubContext;
        }

        // Öğrenci / ziyaretçi ana sayfası
        public async Task<IActionResult> Index()
        {
            ViewBag.LessonCount = await _lessonRepo.Where(l => l.IsActive).CountAsync();
            ViewBag.HomeworkCount = await _homeworkRepo.Where(h => h.IsActive).CountAsync();
            ViewBag.ClassroomCount = await _classroomRepo.Where(c => c.IsActive).CountAsync();

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
                ViewBag.CurrentUser = await _userRepo.GetByStringIdAsync(userId);

                var atamalar = await _assignmentRepo.GetByStudentIdAsync(userId);
                var teslimler = await _submissionRepo.GetByStudentIdAsync(userId);

                ViewBag.AssignedCount = atamalar.Count;
                ViewBag.PendingCount = atamalar.Count(a => !a.IsCompleted);
                ViewBag.CompletedCount = atamalar.Count(a => a.IsCompleted);
                ViewBag.ApprovedCount = teslimler.Count(s => s.Status == 1);
                ViewBag.UpcomingAssignments = atamalar.Take(5).ToList();
                ViewBag.RecentSubmissions = teslimler.Take(5).ToList();
            }

            return View();
        }

        // Aktif dersleri ve ödevlerini listeler
        public async Task<IActionResult> Lessons()
        {
            var lessons = await _lessonRepo.Where(l => l.IsActive)
                .Include(l => l.Homeworks.Where(h => h.IsActive))
                .OrderBy(l => l.Name)
                .ToListAsync();

            return View(lessons);
        }

        // Giriş yapan öğrenciye atanan ödevleri listeler ve filtreler
        [Authorize]
        public async Task<IActionResult> MyHomeworks(int? lessonId, string? status)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var atamalar = await _assignmentRepo.GetByStudentIdAsync(userId);
            var teslimler = await _submissionRepo.GetByStudentIdAsync(userId);

            if (lessonId.HasValue && lessonId.Value > 0)
                atamalar = atamalar.Where(a => a.Homework.LessonId == lessonId.Value).ToList();

            if (status == "completed")
                atamalar = atamalar.Where(a => a.IsCompleted).ToList();
            else if (status == "pending")
                atamalar = atamalar.Where(a => !a.IsCompleted).ToList();

            ViewBag.Lessons = await _lessonRepo.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync();
            ViewBag.SelectedLessonId = lessonId;
            ViewBag.SelectedStatus = status;

            var model = new List<HomeworkAssignmentListItem>();
            foreach (var a in atamalar)
            {
                var teslim = teslimler.FirstOrDefault(s => s.HomeworkId == a.HomeworkId);

                string sinifAdi = "Genel";
                if (a.Classroom != null) sinifAdi = a.Classroom.Name;
                else if (a.Student.Classroom != null) sinifAdi = a.Student.Classroom.Name;

                string aciklama = string.IsNullOrWhiteSpace(a.Note) ? a.Homework.Description : a.Note;

                model.Add(new HomeworkAssignmentListItem
                {
                    Id = a.Id,
                    HomeworkId = a.HomeworkId,
                    HomeworkTitle = a.Homework.Title,
                    LessonId = a.Homework.LessonId,
                    LessonName = a.Homework.Lesson.Name,
                    LessonCode = a.Homework.Lesson.Code,
                    StudentId = a.StudentId,
                    StudentName = a.Student.FullName,
                    ClassroomName = sinifAdi,
                    AssignedDate = a.AssignedDate,
                    DueDate = a.CustomDueDate ?? a.Homework.DueDate,
                    CustomDueDate = a.CustomDueDate,
                    Note = aciklama,
                    IsCompleted = a.IsCompleted || teslim != null,
                    SubmissionStatus = teslim?.Status,
                    SubmissionFileUrl = teslim?.FileUrl
                });
            }

            return View(model);
        }

        // Öğrencinin kendi ödev teslim geçmişi
        [Authorize]
        public async Task<IActionResult> MySubmissions()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var teslimler = await _submissionRepo.GetByStudentIdAsync(userId);
            return View(teslimler);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        // Giriş sayfası
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null || !user.IsActive)
            {
                _notyf.Error("Öğrenci Numarası veya Parola Geçersizdir!");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.KeepMe, false);
            if (!result.Succeeded)
            {
                _notyf.Error("Öğrenci Numarası veya Parola Geçersizdir!");
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        // Yeni öğrenci kayıt sayfası
        public async Task<IActionResult> Register()
        {
            await SiniflariYukleAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                await SiniflariYukleAsync();
                return View(model);
            }

            if (await _userManager.FindByNameAsync(model.UserName) != null)
            {
                _notyf.Error("Girilen Öğrenci Numarası Kayıtlıdır!");
                await SiniflariYukleAsync();
                return View(model);
            }

            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                _notyf.Error("Girilen E-Posta Adresi Kayıtlıdır!");
                await SiniflariYukleAsync();
                return View(model);
            }

            var yeniKullanici = new AppUser
            {
                FullName = model.FullName,
                UserName = model.UserName,
                Email = model.Email,
                ClassroomId = model.ClassroomId,
                PhotoUrl = "no-img.png",
                Role = "Uye",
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
                await SiniflariYukleAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(yeniKullanici, "Ogrenci");

            // Admin paneline SignalR ile yeni kayıt bildirimi gönder
            var counts = new
            {
                classrooms = await _classroomRepo.CountAsync(),
                lessons = await _lessonRepo.CountAsync(),
                homeworks = await _homeworkRepo.CountAsync(),
                assignments = await _assignmentRepo.CountAsync(),
                submissions = await _submissionRepo.CountAsync(),
                users = await _userRepo.CountAsync()
            };

            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                type = "primary",
                title = "Yeni Öğrenci Kaydı",
                message = yeniKullanici.FullName + " (" + yeniKullanici.UserName + ") sisteme kayıt oldu.",
                time = DateTime.Now.ToString("HH:mm:ss"),
                counts = counts
            });

            _notyf.Success("Üye Kaydı Yapılmıştır. Oturum Açınız.");
            return RedirectToAction("Login");
        }

        // Profil sayfası
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var user = await _userRepo.GetByStringIdAsync(userId);
            if (user == null)
                return RedirectToAction("Login");

            await SiniflariYukleAsync();

            return View(new ProfileModel
            {
                FullName = user.FullName,
                UserName = user.UserName,
                Email = user.Email ?? "",
                ClassroomId = user.ClassroomId,
                ClassroomName = user.Classroom != null ? user.Classroom.Name : "Atanmadı",
                PhotoUrl = user.PhotoUrl
            });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(ProfileModel model)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                model.UserName = user.UserName;
                model.PhotoUrl = user.PhotoUrl;
                await SiniflariYukleAsync();
                return View(model);
            }

            var ayniMail = await _userManager.FindByEmailAsync(model.Email);
            if (ayniMail != null && ayniMail.Id != user.Id)
            {
                _notyf.Error("Bu E-Posta adresi başka bir kullanıcıya kayıtlı!");
                model.UserName = user.UserName;
                model.PhotoUrl = user.PhotoUrl;
                await SiniflariYukleAsync();
                return View(model);
            }

            // Yeni fotoğraf seçildiyse kaydet
            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                string klasor = Path.Combine(_env.WebRootPath, "userPhotos");
                Directory.CreateDirectory(klasor);

                string dosyaAdi = Guid.NewGuid() + Path.GetExtension(model.PhotoFile.FileName);
                string tamYol = Path.Combine(klasor, dosyaAdi);

                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                await model.PhotoFile.CopyToAsync(stream);
                }

                user.PhotoUrl = dosyaAdi;
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            if (!User.IsInRole("Admin"))
            {
                user.ClassroomId = model.ClassroomId;
            }
            user.Updated = DateTime.Now;
            await _userRepo.UpdateAsync(user);

            await _userManager.UpdateAsync(user);
            await _signInManager.RefreshSignInAsync(user);

            _notyf.Success("Profiliniz güncellenmiştir.");
            return RedirectToAction("Profile");
        }

        // Çıkış işlemi
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index");
        }

        // Dropdown için aktif sınıfları yükler
        private async Task SiniflariYukleAsync()
        {
            var siniflar = await _classroomRepo.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            var liste = new List<SelectListItem>();

            foreach (var c in siniflar)
        {
                liste.Add(new SelectListItem
            {
                    Text = c.Name,
                    Value = c.Id.ToString()
                });
        }

            ViewBag.Classrooms = liste;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
