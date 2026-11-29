using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using uy01.Models;
using uy01.Repositories;
using uy01.ViewModels;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClassroomController : Controller
    {
        private readonly ClassroomRepository _classroomRepo;
        private readonly UserRepository _userRepo;
        private readonly UserManager<AppUser> _userManager;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;

        public ClassroomController(
            ClassroomRepository classroomRepo,
            UserRepository userRepo,
            UserManager<AppUser> userManager,
            IMapper mapper,
            INotyfService notyf)
        {
            _classroomRepo = classroomRepo;
            _userRepo = userRepo;
            _userManager = userManager;
            _mapper = mapper;
            _notyf = notyf;
        }

        // Sınıfları listeler
        public async Task<IActionResult> Index()
        {
            var classes = await _classroomRepo.GetAllWithStudentsAsync();
            var model = _mapper.Map<List<ClassroomModel>>(classes);
            return View(model);
        }

        public IActionResult Add()
        {
            return View(new ClassroomModel { IsActive = true });
        }

        [HttpPost]
        public async Task<IActionResult> Add(ClassroomModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool varMi = await _classroomRepo.Where(c => c.Name == model.Name).AnyAsync();
            if (varMi)
            {
                _notyf.Error("Bu sınıf adı zaten kayıtlıdır!");
                return View(model);
            }

            var classroom = new Classroom
            {
                Name = model.Name.Trim(),
                Description = model.Description,
                IsActive = model.IsActive,
                Created = DateTime.Now,
                Updated = DateTime.Now
            };

            await _classroomRepo.AddAsync(classroom);
            _notyf.Success("Sınıf eklendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(int id)
        {
            var classroom = await _classroomRepo.GetByIdAsync(id);
            if (classroom == null)
                return NotFound();

            return View(_mapper.Map<ClassroomModel>(classroom));
        }

        [HttpPost]
        public async Task<IActionResult> Update(ClassroomModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var classroom = await _classroomRepo.GetByIdAsync(model.Id);
            if (classroom == null)
                return NotFound();

            bool varMi = await _classroomRepo.Where(c => c.Name == model.Name && c.Id != model.Id).AnyAsync();
            if (varMi)
            {
                _notyf.Error("Bu sınıf adı zaten kayıtlıdır!");
                return View(model);
            }

            classroom.Name = model.Name.Trim();
            classroom.Description = model.Description;
            classroom.IsActive = model.IsActive;
            classroom.Updated = DateTime.Now;

            await _classroomRepo.UpdateAsync(classroom);
            _notyf.Success("Sınıf güncellendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var classroom = await _classroomRepo.GetByIdWithStudentsAsync(id);
            if (classroom == null)
                return NotFound();

            return View(_mapper.Map<ClassroomModel>(classroom));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(ClassroomModel model)
        {
            await _classroomRepo.DeleteAsync(model.Id);
            _notyf.Success("Sınıf silindi.");
            return RedirectToAction("Index");
        }

        // Sınıftaki öğrencileri ve sınıfa eklenebilecek diğer öğrencileri gösterir
        public async Task<IActionResult> Students(int id)
        {
            var classroom = await _classroomRepo.GetByIdWithStudentsAsync(id);
            if (classroom == null)
                return NotFound();

            var tumKullanicilar = await _userRepo.GetAllWithClassroomAsync();
            var eklenebilirOgrenciler = new List<AppUser>();

            foreach (var u in tumKullanicilar)
            {
                bool adminMi = await _userManager.IsInRoleAsync(u, "Admin");
                if (!adminMi && u.ClassroomId != id)
                {
                    eklenebilirOgrenciler.Add(u);
                }
            }

            ViewBag.Classroom = classroom;
            ViewBag.AvailableStudents = eklenebilirOgrenciler;

            var sinifOgrencileri = classroom.Students.OrderBy(s => s.FullName).ToList();
            return View(sinifOgrencileri);
        }

        // AJAX: Öğrenciyi sınıfa ekler
        [HttpPost]
        public async Task<IActionResult> AddStudentToClass(int classroomId, string studentId)
        {
            var student = await _userRepo.GetByStringIdAsync(studentId);
            if (student == null)
                return Json(new { status = false, message = "Öğrenci bulunamadı." });

            student.ClassroomId = classroomId;
            student.Updated = DateTime.Now;
            await _userRepo.UpdateAsync(student);

            return Json(new { status = true, message = student.FullName + " sınıfa eklendi." });
        }

        // AJAX: Öğrenciyi sınıftan çıkarır
        [HttpPost]
        public async Task<IActionResult> RemoveStudentFromClass(string studentId)
        {
            var student = await _userRepo.GetByStringIdAsync(studentId);
            if (student == null)
                return Json(new { status = false, message = "Öğrenci bulunamadı." });

            student.ClassroomId = null;
            student.Updated = DateTime.Now;
            await _userRepo.UpdateAsync(student);

            return Json(new { status = true, message = student.FullName + " sınıftan çıkarıldı." });
        }
    }
}
