using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using uy01.Repositories;

namespace uy01.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly LessonRepository _lessonRepo;
        private readonly HomeworkRepository _homeworkRepo;
        private readonly UserRepository _userRepo;
        private readonly SubmissionRepository _submissionRepo;

        public AdminController(
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            UserRepository userRepo,
            SubmissionRepository submissionRepo)
        {
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _userRepo = userRepo;
            _submissionRepo = submissionRepo;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.LessonCount = await _lessonRepo.CountAsync();
            ViewBag.HomeworkCount = await _homeworkRepo.CountAsync();
            ViewBag.UserCount = await _userRepo.CountAsync();
            ViewBag.SubmissionCount = await _submissionRepo.CountAsync();

            return View();
        }
    }
}
