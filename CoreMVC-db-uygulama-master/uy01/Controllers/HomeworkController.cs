using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HomeworkController : Controller
    {
        private readonly HomeworkRepository _homeworkRepo;
        private readonly LessonRepository _lessonRepo;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;

        public HomeworkController(
            HomeworkRepository homeworkRepo,
            LessonRepository lessonRepo,
            IMapper mapper,
            INotyfService notyf)
        {
            _homeworkRepo = homeworkRepo;
            _lessonRepo = lessonRepo;
            _mapper = mapper;
            _notyf = notyf;
        }

        // Ödevleri ders bilgisiyle listeler
        public async Task<IActionResult> Index()
        {
            var homeworks = await _homeworkRepo.GetAllWithLessonAsync();
            var model = _mapper.Map<List<HomeworkModel>>(homeworks);
            return View(model);
        }

        // Yeni ödev ekleme sayfası
        public async Task<IActionResult> Add()
        {
            await DersleriYukleAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Add(HomeworkModel model)
        {
            if (!ModelState.IsValid)
            {
                await DersleriYukleAsync();
                return View(model);
            }

            bool varMi = await _homeworkRepo.Where(s => s.Title == model.Title && s.LessonId == model.LessonId).AnyAsync();
            if (varMi)
            {
                _notyf.Error(model.Title + " adlı ödev zaten kayıtlı!");
                await DersleriYukleAsync();
                return View(model);
            }

            var now = DateTime.Now;
            var homework = new Homework
            {
                Title = model.Title,
                Description = model.Description,
                DueDate = model.DueDate,
                IsActive = model.IsActive,
                LessonId = model.LessonId,
                Created = DateTime.Now,
                Updated = DateTime.Now
            };

            await _homeworkRepo.AddAsync(homework);
            _notyf.Success("Ödev Eklendi.");
            return RedirectToAction("Index");
        }

        // Ödev düzenleme sayfası
        public async Task<IActionResult> Update(int id)
        {
            var homework = await _homeworkRepo.GetByIdAsync(id);
            if (homework == null)
                return NotFound();

            await DersleriYukleAsync();
            var model = _mapper.Map<HomeworkModel>(homework);
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Update(HomeworkModel model)
        {
            if (!ModelState.IsValid)
            {
                await DersleriYukleAsync();
                return View(model);
            }

            var homework = await _homeworkRepo.GetByIdAsync(model.Id);
            if (homework == null)
                return NotFound();

            homework.Title = model.Title;
            homework.Description = model.Description;
            homework.DueDate = model.DueDate;
            homework.IsActive = model.IsActive;
            homework.LessonId = model.LessonId;
            homework.Updated = DateTime.Now;

            await _homeworkRepo.UpdateAsync(homework);
            _notyf.Success("Ödev Güncellendi.");
            return RedirectToAction("Index");
        }

        // Ödev silme onay sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var homework = await _homeworkRepo.GetByIdAsync(id);
            if (homework == null)
                return NotFound();

            var model = _mapper.Map<HomeworkModel>(homework);
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(HomeworkModel model)
        {
            await _homeworkRepo.DeleteAsync(model.Id);
            _notyf.Success("Ödev Silindi.");
            return RedirectToAction("Index");
        }

        // Dropdown için ders listesini hazırlar
        private async Task DersleriYukleAsync()
        {
            var lessons = await _lessonRepo.GetAllAsync();
            var liste = new List<SelectListItem>();

            foreach (var ders in lessons)
            {
                liste.Add(new SelectListItem
            {
                    Text = ders.Name,
                    Value = ders.Id.ToString()
                });
            }

            ViewBag.Lessons = liste;
        }
    }
}
