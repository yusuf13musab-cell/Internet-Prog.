using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using uy01.Hubs;
using uy01.Repositories;

namespace uy01.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ClassroomRepository _classroomRepo;
        private readonly LessonRepository _lessonRepo;
        private readonly HomeworkRepository _homeworkRepo;
        private readonly HomeworkAssignmentRepository _assignmentRepo;
        private readonly UserRepository _userRepo;
        private readonly SubmissionRepository _submissionRepo;
        private readonly IHubContext<PortalHub> _hubContext;

        public AdminController(
            ClassroomRepository classroomRepo,
            LessonRepository lessonRepo,
            HomeworkRepository homeworkRepo,
            HomeworkAssignmentRepository assignmentRepo,
            UserRepository userRepo,
            SubmissionRepository submissionRepo,
            IHubContext<PortalHub> hubContext)
        {
            _classroomRepo = classroomRepo;
            _lessonRepo = lessonRepo;
            _homeworkRepo = homeworkRepo;
            _assignmentRepo = assignmentRepo;
            _userRepo = userRepo;
            _submissionRepo = submissionRepo;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ClassroomCount = await _classroomRepo.CountAsync();
            ViewBag.LessonCount = await _lessonRepo.CountAsync();
            ViewBag.HomeworkCount = await _homeworkRepo.CountAsync();
            ViewBag.AssignmentCount = await _assignmentRepo.CountAsync();
            ViewBag.UserCount = await _userRepo.CountAsync();
            ViewBag.SubmissionCount = await _submissionRepo.CountAsync();

            var recentSubmissions = (await _submissionRepo.GetAllOrderedAsync()).Take(6).ToList();
            ViewBag.RecentSubmissions = recentSubmissions;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendTestSignal(string? message)
        {
            var text = string.IsNullOrWhiteSpace(message)
                ? "SignalR canlı bağlantı testi başarılı!"
                : message.Trim();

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
                type = "info",
                title = "Yönetici Canlı Testi",
                message = text,
                time = DateTime.Now.ToString("HH:mm:ss"),
                counts
            });

            return Json(new { status = true });
        }
    }
}
