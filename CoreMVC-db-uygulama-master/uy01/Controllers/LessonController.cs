using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LessonController : Controller
    {
        private readonly LessonRepository _lessonRepo;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;

        public LessonController(LessonRepository lessonRepo, IMapper mapper, INotyfService notyf)
        {
            _lessonRepo = lessonRepo;
            _mapper = mapper;
            _notyf = notyf;
        }

        // Dersleri listeler
        public async Task<IActionResult> Index()
        {
            var lessons = await _lessonRepo.GetAllAsync();
            var model = _mapper.Map<List<LessonModel>>(lessons);
            return View(model);
        }

        // Yeni ders ekleme sayfası
        public IActionResult Add()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Add(LessonModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool varMi = await _lessonRepo.Where(s => s.Name == model.Name).AnyAsync();
            if (varMi)
            {
                _notyf.Error("Girilen Ders Adı Kayıtlıdır!");
                return View(model);
            }

            var now = DateTime.Now;
            var lesson = _mapper.Map<Lesson>(model);
            lesson.Created = DateTime.Now;
            lesson.Updated = DateTime.Now;

            await _lessonRepo.AddAsync(lesson);
            _notyf.Success("Ders Eklendi.");
            return RedirectToAction("Index");
        }

        // Ders düzenleme sayfası
        public async Task<IActionResult> Update(int id)
        {
            var lesson = await _lessonRepo.GetByIdAsync(id);
            if (lesson == null)
                return NotFound();

            var model = _mapper.Map<LessonModel>(lesson);
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Update(LessonModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var lesson = await _lessonRepo.GetByIdAsync(model.Id);
            if (lesson == null)
                return NotFound();

            bool varMi = await _lessonRepo.Where(s => s.Name == model.Name && s.Id != model.Id).AnyAsync();
            if (varMi)
            {
                _notyf.Error("Girilen Ders Adı Kayıtlıdır!");
                return View(model);
            }

            lesson.Name = model.Name;
            lesson.Code = model.Code;
            lesson.IsActive = model.IsActive;
            lesson.Updated = DateTime.Now;

            await _lessonRepo.UpdateAsync(lesson);
            _notyf.Success("Ders Güncellendi.");
            return RedirectToAction("Index");
        }

        // Ders silme onay sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var lesson = await _lessonRepo.GetByIdAsync(id);
            if (lesson == null)
                return NotFound();

            var model = _mapper.Map<LessonModel>(lesson);
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(LessonModel model)
        {
            await _lessonRepo.DeleteAsync(model.Id);
            _notyf.Success("Ders Silindi.");
            return RedirectToAction("Index");
        }
    }
}
