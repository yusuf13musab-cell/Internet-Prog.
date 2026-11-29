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
    [Authorize]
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

        public async Task<IActionResult> Index()
        {
            var homeworks = await _homeworkRepo.Where(x => true).Include(x => x.Lesson).ToListAsync();
            var homeworkModels = _mapper.Map<List<HomeworkModel>>(homeworks);
            return View(homeworkModels);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Add()
        {
            await LoadLessonsAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Add(HomeworkModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadLessonsAsync();
                return View(model);
            }

            if (await _homeworkRepo.Where(s => s.Title == model.Title && s.LessonId == model.LessonId).AnyAsync())
            {
                _notyf.Error(model.Title + " adlı ödev kayıtlıdır!");
                await LoadLessonsAsync();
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
                Created = now,
                Updated = now
            };

            await _homeworkRepo.AddAsync(homework);
            _notyf.Success("Ödev Eklendi.");
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id)
        {
            var homework = await _homeworkRepo.GetByIdAsync(id);
            if (homework == null)
                return NotFound();

            await LoadLessonsAsync();
            return View(_mapper.Map<HomeworkModel>(homework));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Update(HomeworkModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadLessonsAsync();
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

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var homework = await _homeworkRepo.GetByIdAsync(id);
            if (homework == null)
                return NotFound();

            return View(_mapper.Map<HomeworkModel>(homework));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(HomeworkModel model)
        {
            await _homeworkRepo.DeleteAsync(model.Id);
            _notyf.Success("Ödev Silindi.");
            return RedirectToAction("Index");
        }

        private async Task LoadLessonsAsync()
        {
            var lessons = await _lessonRepo.GetAllAsync();
            ViewBag.Lessons = lessons.Select(x => new SelectListItem
            {
                Text = x.Name,
                Value = x.Id.ToString()
            }).ToList();
        }
    }
}
