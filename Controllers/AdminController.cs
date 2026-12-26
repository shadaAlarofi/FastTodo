using FastTodo.Filters;
using FastTodo.Models;
using FastTodo.Models.ViewModels;
using FastTodo.Resources;
using FastTodo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

namespace FastTodo.Controllers
{
    [SessionAuthorize(Roles.Admin)]
    public class AdminController : Controller
    {
        private const int PageSize = 15;

        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;
        private readonly IStringLocalizer<SharedResource> _text;

        public AdminController(ApplicationDbContext context, AuditService audit, IStringLocalizer<SharedResource> text)
        {
            _context = context;
            _audit = audit;
            _text = text;
        }

        // ================= DASHBOARD =================
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;
            return View(new AdminDashboardViewModel
            {
                UserCount = await _context.Users.CountAsync(),
                Tasks = new TaskStats
                {
                    Total = await _context.Tasks.CountAsync(),
                    Pending = await _context.Tasks.CountAsync(t => t.Status == TaskStatus.Pending),
                    Completed = await _context.Tasks.CountAsync(t => t.Status == TaskStatus.Completed),
                    Overdue = await _context.Tasks.CountAsync(t => t.Status == TaskStatus.Pending && t.DueDate < today)
                },
                RecentActivity = await _context.AuditLogs.OrderByDescending(l => l.AuditLogId).Take(6).AsNoTracking().ToListAsync()
            });
        }

        // ================= USERS =================
        public async Task<IActionResult> Users(string? search, int page = 1)
        {
            var users = _context.Users.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();
                users = users.Where(u => u.UserName.Contains(text) || u.Email.Contains(text));
            }

            ViewBag.Search = search;
            return View(await PagedList<UserViewModel>.CreateAsync(
                users.OrderByDescending(u => u.UserId).Select(u => new UserViewModel
                {
                    UserId = u.UserId,
                    UserName = u.UserName,
                    Email = u.Email,
                    CreatedAt = u.CreatedAt,
                    TaskCount = u.Tasks.Count
                }), page, PageSize));
        }

        public async Task<IActionResult> UserDetails(int id)
        {
            var user = await _context.Users.Include(u => u.Tasks).AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
            return user == null ? NotFound() : View(user);
        }

        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.Include(u => u.Tasks).AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
            return user == null ? NotFound() : View(user);
        }

        [HttpPost, ActionName("DeleteUser")]
        public async Task<IActionResult> DeleteUserConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            _context.Users.Remove(user);
            _audit.Add("Delete", nameof(User), id, user.Email);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["User deleted"].Value;
            return RedirectToAction("Users");
        }

        // ================= TASKS =================
        public async Task<IActionResult> AllTasks(TaskQuery query) =>
            View(new TaskListViewModel
            {
                Query = query,
                Tasks = await PagedList<TaskItem>.CreateAsync(
                    query.Apply(_context.Tasks.Include(t => t.User).AsNoTracking()), query.Page, PageSize)
            });

        public async Task<IActionResult> TaskDetails(int id)
        {
            var task = await FindTaskAsync(id);
            return task == null ? NotFound() : View(task);
        }

        public async Task<IActionResult> EditTask(int id)
        {
            var task = await FindTaskAsync(id);
            return task == null ? NotFound() : View(TaskEditViewModel.From(task));
        }

        [HttpPost]
        public async Task<IActionResult> EditTask(int id, TaskEditViewModel model)
        {
            var task = await FindTaskAsync(id);
            if (task == null)
                return NotFound();
            if (!ModelState.IsValid)
                return View(model);

            model.ApplyTo(task);
            _audit.Add("Edit", "Task", id, $"{task.Title} ({task.User.Email})");
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Task updated"].Value;
            return RedirectToAction("AllTasks");
        }

        public async Task<IActionResult> DeleteTask(int id)
        {
            var task = await FindTaskAsync(id);
            return task == null ? NotFound() : View(task);
        }

        [HttpPost, ActionName("DeleteTask")]
        public async Task<IActionResult> DeleteTaskConfirmed(int id)
        {
            var task = await FindTaskAsync(id);
            if (task == null)
                return NotFound();

            _context.Tasks.Remove(task);
            _audit.Add("Delete", "Task", id, $"{task.Title} ({task.User.Email})");
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Task deleted"].Value;
            return RedirectToAction("AllTasks");
        }

        // ================= AUDIT LOG =================
        public async Task<IActionResult> AuditLog(string? operation, int page = 1)
        {
            var logs = _context.AuditLogs.AsNoTracking();
            if (!string.IsNullOrEmpty(operation))
                logs = logs.Where(l => l.Action == operation);

            ViewBag.Operation = operation;
            ViewBag.Operations = await _context.AuditLogs.Select(l => l.Action).Distinct().OrderBy(a => a).ToListAsync();
            return View(await PagedList<AuditLog>.CreateAsync(logs.OrderByDescending(l => l.AuditLogId), page, PageSize));
        }

        private Task<TaskItem?> FindTaskAsync(int id) =>
            _context.Tasks.Include(t => t.User).Include(t => t.Category).FirstOrDefaultAsync(t => t.TaskId == id);
    }
}
