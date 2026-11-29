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
    [Authorize]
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

        public async Task<IActionResult> Index()
        {
            var lessons = await _lessonRepo.GetAllAsync();
            return View(_mapper.Map<List<LessonModel>>(lessons));
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Add() => View();

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Add(LessonModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (await _lessonRepo.Where(s => s.Name == model.Name).AnyAsync())
            {
                _notyf.Error("Girilen Ders Adı Kayıtlıdır!");
                return View(model);
            }

            var now = DateTime.Now;
            var lesson = _mapper.Map<Lesson>(model);
            lesson.Created = now;
            lesson.Updated = now;

            await _lessonRepo.AddAsync(lesson);
            _notyf.Success("Ders Eklendi.");
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id)
        {
            var lesson = await _lessonRepo.GetByIdAsync(id);
            if (lesson == null)
                return NotFound();

            return View(_mapper.Map<LessonModel>(lesson));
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

            if (await _lessonRepo.Where(s => s.Name == model.Name && s.Id != model.Id).AnyAsync())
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

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var lesson = await _lessonRepo.GetByIdAsync(id);
            if (lesson == null)
                return NotFound();

            return View(_mapper.Map<LessonModel>(lesson));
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
