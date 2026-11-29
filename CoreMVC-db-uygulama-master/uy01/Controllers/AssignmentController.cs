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
    [Authorize(Roles = "Admin")]
    public class AssignmentController : Controller
    {
        private readonly HomeworkAssignmentRepository _assignmentRepo;
        private readonly ClassroomRepository _classroomRepo;
        private readonly LessonRepository _lessonRepo;
        private readonly HomeworkRepository _homeworkRepo;
        private readonly UserRepository _userRepo;
        private readonly SubmissionRepository _submissionRepo;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<PortalHub> _hubContext;

        public AssignmentController(
            HomeworkAssignmentRepository assignmentRepo,
            ClassroomRepository classroomRepo,
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            UserRepository userRepo,
            SubmissionRepository submissionRepo,
            UserManager<AppUser> userManager,
            IHubContext<PortalHub> hubContext)
        {
            _assignmentRepo = assignmentRepo;
            _classroomRepo = classroomRepo;
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _userRepo = userRepo;
            _submissionRepo = submissionRepo;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        // Ödev dağıtım / atama sayfasını açar
        public async Task<IActionResult> Index()
        {
            ViewBag.Classrooms = await _classroomRepo.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            ViewBag.Lessons = await _lessonRepo.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync();
            ViewBag.Homeworks = await _homeworkRepo.GetAllWithLessonAsync();
            ViewBag.Students = await OgrencileriGetirAsync();

            var atamalar = await _assignmentRepo.GetAllAsync();
            ViewBag.TotalAssignments = atamalar.Count;
            ViewBag.CompletedAssignments = atamalar.Count(a => a.IsCompleted);
            ViewBag.PendingAssignments = atamalar.Count(a => !a.IsCompleted);
            ViewBag.ClassroomCount = await _classroomRepo.CountAsync();

            return View();
        }

        // AJAX: Derse göre aktif ödevleri getirir
        public async Task<IActionResult> GetHomeworksByLesson(int lessonId)
        {
            var query = _homeworkRepo.Where(h => h.IsActive);
            if (lessonId > 0)
                query = query.Where(h => h.LessonId == lessonId);

            var list = await query
                .OrderBy(h => h.Title)
                .Select(h => new
                {
                    id = h.Id,
                    title = h.Title,
                    dueDate = h.DueDate.ToString("yyyy-MM-dd")
                })
                .ToListAsync();

            return Json(list);
        }

        // AJAX: Sınıfa göre öğrencileri getirir
        public async Task<IActionResult> GetStudentsByClassroom(int? classroomId)
        {
            var ogrenciler = await OgrencileriGetirAsync();
            var sonuc = new List<object>();

            foreach (var u in ogrenciler)
            {
                if (classroomId.HasValue && classroomId.Value > 0 && u.ClassroomId != classroomId.Value)
                    continue;
                if (classroomId.HasValue && classroomId.Value == -1 && u.ClassroomId != null)
                    continue;

                sonuc.Add(new
                {
                    id = u.Id,
                    fullName = u.FullName,
                    userName = u.UserName,
                    classroomName = u.Classroom != null ? u.Classroom.Name : "Sınıfsız"
                });
            }

            return Json(sonuc);
        }

        // AJAX: Filtrelere göre ödev atamalarını listeler
        public async Task<IActionResult> List(int? classroomId, int? lessonId, int? homeworkId, string? studentId, string? status)
        {
            var query = _assignmentRepo.QueryWithDetails();

            if (classroomId.HasValue && classroomId.Value > 0)
                query = query.Where(a => a.ClassroomId == classroomId.Value || a.Student.ClassroomId == classroomId.Value);

            if (lessonId.HasValue && lessonId.Value > 0)
                query = query.Where(a => a.Homework.LessonId == lessonId.Value);

            if (homeworkId.HasValue && homeworkId.Value > 0)
                query = query.Where(a => a.HomeworkId == homeworkId.Value);

            if (!string.IsNullOrWhiteSpace(studentId))
                query = query.Where(a => a.StudentId == studentId);

            if (status == "completed")
                query = query.Where(a => a.IsCompleted);
            else if (status == "pending")
                query = query.Where(a => !a.IsCompleted);

            var atamalar = await query.OrderByDescending(a => a.AssignedDate).ToListAsync();
            var teslimler = await _submissionRepo.GetAllAsync();
            var liste = new List<HomeworkAssignmentListItem>();

            foreach (var a in atamalar)
            {
                var teslim = teslimler
                    .Where(s => s.StudentId == a.StudentId && s.HomeworkId == a.HomeworkId)
                    .OrderByDescending(s => s.SubmittedAt)
                    .FirstOrDefault();

                string sinifAdi = "Sınıfsız";
                if (a.Classroom != null) sinifAdi = a.Classroom.Name;
                else if (a.Student.Classroom != null) sinifAdi = a.Student.Classroom.Name;

                liste.Add(new HomeworkAssignmentListItem
                {
                    Id = a.Id,
                    HomeworkId = a.HomeworkId,
                    HomeworkTitle = a.Homework.Title,
                    LessonId = a.Homework.LessonId,
                    LessonName = a.Homework.Lesson.Name,
                    LessonCode = a.Homework.Lesson.Code,
                    StudentId = a.StudentId,
                    StudentName = a.Student.FullName,
                    StudentNumber = a.Student.UserName ?? "",
                    ClassroomId = a.ClassroomId ?? a.Student.ClassroomId,
                    ClassroomName = sinifAdi,
                    AssignedDate = a.AssignedDate,
                    DueDate = a.CustomDueDate ?? a.Homework.DueDate,
                    CustomDueDate = a.CustomDueDate,
                    Note = a.Note,
                    IsCompleted = a.IsCompleted || teslim != null,
                    SubmissionStatus = teslim?.Status,
                    SubmissionFileUrl = teslim?.FileUrl
                });
            }

            return Json(liste);
        }

        // AJAX: Seçilen sınıftaki tüm öğrencilere ödev atar
        [HttpPost]
        public async Task<IActionResult> AssignToClassroom(AssignToClassroomModel model)
        {
            if (model.ClassroomId <= 0 || model.HomeworkId <= 0)
                return Json(new { status = false, message = "Lütfen sınıf, ders ve ödev seçiniz." });

            var sinif = await _classroomRepo.GetByIdWithStudentsAsync(model.ClassroomId);
            if (sinif == null)
                return Json(new { status = false, message = "Seçilen sınıf bulunamadı." });

            var odev = await _homeworkRepo.Where(h => h.Id == model.HomeworkId).Include(h => h.Lesson).FirstOrDefaultAsync();
            if (odev == null)
                return Json(new { status = false, message = "Seçilen ödev bulunamadı." });

            var ogrenciler = new List<AppUser>();
            foreach (var u in sinif.Students)
            {
                if (!await _userManager.IsInRoleAsync(u, "Admin"))
                    ogrenciler.Add(u);
            }

            if (ogrenciler.Count == 0)
                return Json(new { status = false, message = sinif.Name + " sınıfında kayıtlı öğrenci bulunmuyor." });

            int eklenen = 0;
            int atlanan = 0;

            foreach (var ogrenci in ogrenciler)
            {
                if (await _assignmentRepo.ExistsAsync(odev.Id, ogrenci.Id))
                {
                    atlanan++;
                    continue;
                }

                await _assignmentRepo.AddAsync(new HomeworkAssignment
                {
                    HomeworkId = odev.Id,
                    StudentId = ogrenci.Id,
                    ClassroomId = sinif.Id,
                    AssignedDate = DateTime.Now,
                    CustomDueDate = model.CustomDueDate,
                    Note = model.Note,
                    IsCompleted = false,
                    IsActive = true,
                    Created = DateTime.Now,
                    Updated = DateTime.Now
                });
                eklenen++;
            }

            if (eklenen > 0)
            {
                await BildirimGonderAsync(
                    "success",
                    "Sınıfa Ödev Atandı",
                    sinif.Name + " sınıfındaki " + eklenen + " öğrenciye '" + odev.Lesson.Name + " - " + odev.Title + "' ödevi tanımlandı.");
            }

            string mesaj;
            if (eklenen > 0)
            {
                mesaj = sinif.Name + " sınıfından " + eklenen + " öğrenciye ödev tanımlandı.";
                if (atlanan > 0)
                    mesaj += " (" + atlanan + " öğrencide zaten mevcuttu.)";
            }
            else
            {
                mesaj = "Bu ödev " + sinif.Name + " sınıfındaki tüm öğrencilere zaten tanımlanmış.";
            }

            return Json(new { status = eklenen > 0, message = mesaj });
        }

        // AJAX: Seçilen öğrencilere kişi bazlı ödev atar
        [HttpPost]
        public async Task<IActionResult> AssignToStudents(AssignToStudentsModel model)
        {
            if (model.HomeworkId <= 0 || model.StudentIds == null || model.StudentIds.Count == 0)
                return Json(new { status = false, message = "Lütfen ödev ve en az bir öğrenci seçiniz." });

            var odev = await _homeworkRepo.Where(h => h.Id == model.HomeworkId).Include(h => h.Lesson).FirstOrDefaultAsync();
            if (odev == null)
                return Json(new { status = false, message = "Seçilen ödev bulunamadı." });

            int eklenen = 0;
            int atlanan = 0;

            foreach (var studentId in model.StudentIds)
            {
                var ogrenci = await _userRepo.GetByStringIdAsync(studentId);
                if (ogrenci == null)
                    continue;

                if (await _assignmentRepo.ExistsAsync(odev.Id, ogrenci.Id))
                {
                    atlanan++;
                    continue;
                }

                await _assignmentRepo.AddAsync(new HomeworkAssignment
                {
                    HomeworkId = odev.Id,
                    StudentId = ogrenci.Id,
                    ClassroomId = ogrenci.ClassroomId,
                    AssignedDate = DateTime.Now,
                    CustomDueDate = model.CustomDueDate,
                    Note = model.Note,
                    IsCompleted = false,
                    IsActive = true,
                    Created = DateTime.Now,
                    Updated = DateTime.Now
                });
                eklenen++;
            }

            if (eklenen > 0)
            {
                await BildirimGonderAsync(
                    "info",
                    "Kişiye Özel Ödev Atandı",
                    eklenen + " öğrenciye '" + odev.Lesson.Name + " - " + odev.Title + "' ödevi tanımlandı.");
            }

            string mesaj;
            if (eklenen > 0)
            {
                mesaj = eklenen + " öğrenciye ödev başarıyla tanımlandı.";
                if (atlanan > 0)
                    mesaj += " (" + atlanan + " öğrencide zaten mevcuttu.)";
            }
            else
            {
                mesaj = "Seçilen öğrencilere bu ödev zaten tanımlanmış.";
            }

            return Json(new { status = eklenen > 0, message = mesaj });
        }

        // AJAX: Atama notunu veya özel teslim tarihini günceller
        [HttpPost]
        public async Task<IActionResult> UpdateAssignment(int id, DateTime? customDueDate, string? note)
        {
            var atama = await _assignmentRepo.GetByIdAsync(id);
            if (atama == null)
                return Json(new { status = false, message = "Atama kaydı bulunamadı." });

            atama.CustomDueDate = customDueDate;
            atama.Note = note;
            atama.Updated = DateTime.Now;
            await _assignmentRepo.UpdateAsync(atama);

            return Json(new { status = true, message = "Atama detayları güncellendi." });
        }

        // AJAX: Ödev atamasını siler
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var atama = await _assignmentRepo.GetByIdAsync(id);
            if (atama == null)
                return Json(new { status = false, message = "Atama kaydı bulunamadı." });

            await _assignmentRepo.DeleteAsync(id);
            await BildirimGonderAsync("warning", "Ödev Ataması Kaldırıldı", "#" + id + " numaralı ödev ataması kaldırıldı.");

            return Json(new { status = true, message = "Ödev ataması kaldırıldı." });
        }

        // Yardımcı metot: Admin olmayan kullanıcıları (öğrencileri) getirir
        private async Task<List<AppUser>> OgrencileriGetirAsync()
        {
            var tumKullanicilar = await _userRepo.GetAllWithClassroomAsync();
            var ogrenciler = new List<AppUser>();

            foreach (var u in tumKullanicilar)
            {
                if (!await _userManager.IsInRoleAsync(u, "Admin"))
                    ogrenciler.Add(u);
            }

            return ogrenciler;
        }

        // Yardımcı metot: SignalR ile canlı bildirim ve güncel sayıları gönderir
        private async Task BildirimGonderAsync(string type, string title, string message)
        {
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
                type = type,
                title = title,
                message = message,
                time = DateTime.Now.ToString("HH:mm:ss"),
                counts = counts
            });
        }
    }
}
