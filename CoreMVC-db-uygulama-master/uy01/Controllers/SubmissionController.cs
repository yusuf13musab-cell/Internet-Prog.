using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using uy01.Hubs;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize]
    public class SubmissionController : Controller
    {
        private readonly SubmissionRepository _submissionRepo;
        private readonly LessonRepository _lessonRepo;
        private readonly HomeworkRepository _homeworkRepo;
        private readonly HomeworkAssignmentRepository _assignmentRepo;
        private readonly ClassroomRepository _classroomRepo;
        private readonly UserRepository _userRepo;
        private readonly UserManager<AppUser> _userManager;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<PortalHub> _hubContext;

        public SubmissionController(
            SubmissionRepository submissionRepo,
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            HomeworkAssignmentRepository assignmentRepo,
            ClassroomRepository classroomRepo,
            UserRepository userRepo,
            UserManager<AppUser> userManager,
            IMapper mapper,
            IWebHostEnvironment env,
            IHubContext<PortalHub> hubContext)
        {
            _submissionRepo = submissionRepo;
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _assignmentRepo = assignmentRepo;
            _classroomRepo = classroomRepo;
            _userRepo = userRepo;
            _userManager = userManager;
            _mapper = mapper;
            _env = env;
            _hubContext = hubContext;
        }

        // Admin: Teslim kontrol sayfasını açar
        [Authorize(Roles = "Admin")]
        public IActionResult Index()
        {
            ViewBag.Lessons = await _lessonRepo.Where(x => x.IsActive).ToListAsync();
            return View();
        }

        // Admin: Tüm ödev teslimlerini JSON olarak döner
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> List()
        {
            var list = await _submissionRepo.GetAllOrderedAsync();
            var model = _mapper.Map<List<SubmissionModel>>(list);
            return Json(model);
        }

        // Admin: Tek bir teslim kaydını JSON olarak döner
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return NotFound();

            return Json(_mapper.Map<SubmissionModel>(item));
        }

        // Öğrenci: Ödev dosyası ve notu ile teslim yapar
        [HttpPost]
        public async Task<IActionResult> Add(SubmissionModel model)
        {
            if (User.IsInRole("Admin"))
                return Json(new { status = false, message = "Yöneticiler öğrenci teslimi yapamaz." });

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Json(new { status = false, message = "Oturum bulunamadı." });

            // Ödev seçildiyse veritabanından ders adını ve ödev başlığını al
            Homework? homework = null;
            if (model.HomeworkId.HasValue && model.HomeworkId.Value > 0)
            {
                homework = await _homeworkRepo
                    .Where(h => h.Id == model.HomeworkId.Value)
                    .Include(h => h.Lesson)
                    .FirstOrDefaultAsync();
            }

            string dersAdi = homework != null ? homework.Lesson.Name : (model.LessonName ?? "");
            string odevAdi = homework != null ? homework.Title : (model.HomeworkTitle ?? "");

            if (string.IsNullOrWhiteSpace(dersAdi) || string.IsNullOrWhiteSpace(odevAdi))
                return Json(new { status = false, message = "Lütfen ders ve ödev seçiniz." });

            // Dosya yüklendiyse wwwroot/submissions klasörüne kaydet
            string? dosyaAdi = null;
            if (model.File != null && model.File.Length > 0)
            {
                string klasor = Path.Combine(_env.WebRootPath, "submissions");
                Directory.CreateDirectory(klasor);

                dosyaAdi = Guid.NewGuid() + Path.GetExtension(model.File.FileName);
                string tamYol = Path.Combine(klasor, dosyaAdi);

                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                await model.File.CopyToAsync(stream);
            }
            }

            var teslim = new Submission
            {
                StudentId = user.Id,
                HomeworkId = homework?.Id,
                StudentName = user.FullName,
                LessonName = dersAdi,
                HomeworkTitle = odevAdi,
                Note = model.Note ?? "",
                FileUrl = dosyaAdi,
                Status = 0, // 0: Beklemede
                SubmittedAt = DateTime.Now
            };

            await _submissionRepo.AddAsync(teslim);

            // Öğrenciye bu ödev atanmışsa tamamlandı olarak işaretle
            if (homework != null)
            {
                var atama = await _assignmentRepo
                    .Where(a => a.HomeworkId == homework.Id && a.StudentId == user.Id)
                    .FirstOrDefaultAsync();

                if (atama != null)
                {
                    atama.IsCompleted = true;
                    atama.Updated = DateTime.Now;
                    await _assignmentRepo.UpdateAsync(atama);
                }
            }

            // Admin paneline SignalR ile canlı bildirim gönder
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
                type = "success",
                title = "Yeni Ödev Teslimi!",
                message = user.FullName + " (" + user.UserName + "), '" + dersAdi + " - " + odevAdi + "' ödevini teslim etti.",
                time = DateTime.Now.ToString("HH:mm:ss"),
                counts = counts
            });

            return Json(new { status = true, message = "Ödeviniz başarıyla teslim edildi." });
        }

        // Admin: Teslimin kontrol durumunu günceller (0: Beklemede, 1: Onaylandı, 2: Reddedildi)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, int status)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return Json(new { status = false, message = "Kayıt bulunamadı." });

            item.Status = status;
            await _submissionRepo.UpdateAsync(item);

            string durumMetni = "Beklemede";
            if (status == 1) durumMetni = "Onaylandı";
            else if (status == 2) durumMetni = "Reddedildi";

            await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Teslim Durumu Güncellendi",
                message = item.StudentName + " - '" + item.HomeworkTitle + "' teslimi '" + durumMetni + "' olarak işaretlendi.",
                time = DateTime.Now.ToString("HH:mm:ss")
            });

            return Json(new { status = true, message = "Kontrol durumu güncellendi." });
        }

        // Admin: Teslim kaydını ve varsa dosyasını siler
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return Json(new { status = false, message = "Kayıt bulunamadı." });

            if (!string.IsNullOrEmpty(item.FileUrl))
            {
                string dosyaYolu = Path.Combine(_env.WebRootPath, "submissions", item.FileUrl);
                if (System.IO.File.Exists(dosyaYolu))
                    System.IO.File.Delete(dosyaYolu);
            }

            await _submissionRepo.DeleteAsync(id);
            return Json(new { status = true, message = "Teslim silindi." });
        }
    }
}
