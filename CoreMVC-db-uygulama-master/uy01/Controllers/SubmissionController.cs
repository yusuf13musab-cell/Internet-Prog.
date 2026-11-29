using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _env;

        public SubmissionController(
            SubmissionRepository submissionRepo,
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            IMapper mapper,
            IWebHostEnvironment env)
        {
            _submissionRepo = submissionRepo;
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _mapper = mapper;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Lessons = await _lessonRepo.Where(x => x.IsActive).ToListAsync();
            return View();
        }

        public async Task<IActionResult> GetHomeworksByLesson(int lessonId)
        {
            var list = await _homeworkRepo
                .Where(x => x.LessonId == lessonId && x.IsActive)
                .Select(x => new { id = x.Id, title = x.Title })
                .ToListAsync();

            return Json(list);
        }

        public async Task<IActionResult> List()
        {
            var list = await _submissionRepo.GetAllAsync();
            return Json(_mapper.Map<List<SubmissionModel>>(list));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return NotFound();

            return Json(_mapper.Map<SubmissionModel>(item));
        }

        [HttpPost]
        public async Task<IActionResult> Add(SubmissionModel model)
        {
            if (User.IsInRole("Admin"))
                return Forbid();

            if (string.IsNullOrWhiteSpace(model.LessonName) || string.IsNullOrWhiteSpace(model.HomeworkTitle))
                return Json(new { status = false, message = "Lütfen ders ve ödev seçiniz." });

            string? fileName = null;
            if (model.File != null && model.File.Length > 0)
            {
                var folder = Path.Combine(_env.WebRootPath, "submissions");
                Directory.CreateDirectory(folder);

                fileName = Guid.NewGuid() + Path.GetExtension(model.File.FileName);
                var path = Path.Combine(folder, fileName);
                using var stream = new FileStream(path, FileMode.Create);
                await model.File.CopyToAsync(stream);
            }

            var item = new Submission
            {
                StudentName = User.Identity?.Name ?? "",
                LessonName = model.LessonName,
                HomeworkTitle = model.HomeworkTitle,
                Note = model.Note ?? "",
                FileUrl = fileName,
                Status = 0
            };

            await _submissionRepo.AddAsync(item);
            return Json(new { status = true, message = "Ödev yüklendi." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, int status)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return Json(new { status = false, message = "Kayıt bulunamadı." });

            item.Status = status;
            await _submissionRepo.UpdateAsync(item);
            return Json(new { status = true, message = "Kontrol durumu güncellendi." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _submissionRepo.GetByIdAsync(id);
            if (item == null)
                return Json(new { status = false, message = "Kayıt bulunamadı." });

            if (!string.IsNullOrEmpty(item.FileUrl))
            {
                var path = Path.Combine(_env.WebRootPath, "submissions", item.FileUrl);
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }

            await _submissionRepo.DeleteAsync(id);
            return Json(new { status = true, message = "Teslim silindi." });
        }
    }
}
