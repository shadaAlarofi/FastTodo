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
    /// <summary>مهام المستخدم الحالي. المدير يستخدم AdminController.</summary>
    [SessionAuthorize(Roles.User)]
    public class UserController : Controller
    {
        private const int PageSize = 9;

        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;
        private readonly IStringLocalizer<SharedResource> _text;

        public UserController(ApplicationDbContext context, AuditService audit, IStringLocalizer<SharedResource> text)
        {
            _context = context;
            _audit = audit;
            _text = text;
        }

        private int CurrentUserId => HttpContext.Session.GetCurrentId();

        /// <summary>
        /// كل استعلام عن المهام يبدأ من هنا، فلا يمكن الوصول لمهمة مستخدم آخر بتغيير الرقم في الرابط.
        /// </summary>
        private IQueryable<TaskItem> MyTasks => _context.Tasks.Where(t => t.UserId == CurrentUserId);

        private Task<TaskItem?> FindMineAsync(int id) =>
            MyTasks.Include(t => t.Category).FirstOrDefaultAsync(t => t.TaskId == id);

        // ================= LIST =================
        public async Task<IActionResult> Index(TaskQuery query)
        {
            var today = DateTime.Today;
            var stats = await MyTasks.GroupBy(_ => 1).Select(g => new TaskStats
            {
                Total = g.Count(),
                Pending = g.Count(t => t.Status == TaskStatus.Pending),
                Completed = g.Count(t => t.Status == TaskStatus.Completed),
                Overdue = g.Count(t => t.Status == TaskStatus.Pending && t.DueDate < today)
            }).FirstOrDefaultAsync();

            return View(new TaskListViewModel
            {
                Query = query,
                Stats = stats ?? new TaskStats(),
                Categories = await MyCategoriesAsync(),
                Tasks = await PagedList<TaskItem>.CreateAsync(
                    query.Apply(MyTasks.Include(t => t.Category).AsNoTracking()), query.Page, PageSize)
            });
        }

        // الروابط القديمة تبقى صالحة وتستخدم الفلتر نفسه
        public IActionResult Completed() => RedirectToAction("Index", new { status = TaskStatus.Completed });
        public IActionResult Pending() => RedirectToAction("Index", new { status = TaskStatus.Pending });
        public IActionResult Filter(TaskStatus status) => RedirectToAction("Index", new { status });

        public async Task<IActionResult> Details(int id)
        {
            var task = await FindMineAsync(id);
            return task == null ? NotFound() : View(task);
        }

        // ================= CREATE =================
        public async Task<IActionResult> Create()
        {
            await LoadCategoryNamesAsync();
            return View(new TaskCreateViewModel { DueDate = DateTime.Today });
        }

        [HttpPost]
        public async Task<IActionResult> Create(TaskCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoryNamesAsync();
                return View(model);
            }

            var task = new TaskItem
            {
                Title = model.Title.Trim(),
                Description = model.Description?.Trim() ?? "",
                Priority = model.Priority,
                Status = TaskStatus.Pending,
                DueDate = model.DueDate!.Value,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                UserId = CurrentUserId,
                Category = await FindOrCreateCategoryAsync(model.CategoryName)
            };

            _context.Tasks.Add(task);
            _audit.Add("Create", "Task", null, task.Title);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Task created"].Value;
            return RedirectToAction("Index");
        }

        // ================= EDIT =================
        public async Task<IActionResult> Edit(int id)
        {
            var task = await FindMineAsync(id);
            if (task == null)
                return NotFound();

            await LoadCategoryNamesAsync();
            return View(TaskEditViewModel.From(task));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, TaskEditViewModel model)
        {
            var task = await FindMineAsync(id);
            if (task == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadCategoryNamesAsync();
                return View(model);
            }

            model.ApplyTo(task);
            task.Category = await FindOrCreateCategoryAsync(model.CategoryName);
            _audit.Add("Edit", "Task", task.TaskId, task.Title);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Task updated"].Value;
            return RedirectToAction("Index");
        }

        // ================= STATUS =================
        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int id, TaskStatus status, string? returnUrl)
        {
            var task = await FindMineAsync(id);
            if (task == null)
                return NotFound();
            if (!Enum.IsDefined(status))
                return BadRequest();

            _audit.Add("ChangeStatus", "Task", id, $"{task.Status} -> {status}");
            task.Status = status;
            task.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index")!);
        }

        // ================= DELETE =================
        public async Task<IActionResult> Delete(int id)
        {
            var task = await FindMineAsync(id);
            return task == null ? NotFound() : View(task);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var task = await FindMineAsync(id);
            if (task == null)
                return NotFound();

            _context.Tasks.Remove(task);
            _audit.Add("Delete", "Task", id, task.Title);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Task deleted"].Value;
            return RedirectToAction("Index");
        }

        // ================= EXPORT =================
        /// <summary>يصدّر كل النتائج المطابقة للفلاتر الحالية، لا الصفحة المعروضة فقط.</summary>
        public async Task<IActionResult> Export(TaskQuery query)
        {
            var tasks = await query.Apply(MyTasks.Include(t => t.Category).AsNoTracking()).ToListAsync();
            _audit.Add("Export", "Task", null, $"{tasks.Count} rows");
            await _context.SaveChangesAsync();
            return File(CsvExporter.Tasks(tasks), "text/csv", $"tasks-{DateTime.Today:yyyy-MM-dd}.csv");
        }

        // ================= HELPERS =================
        private Task<List<Category>> MyCategoriesAsync() =>
            _context.Categories.Where(c => c.UserId == CurrentUserId).OrderBy(c => c.Name).AsNoTracking().ToListAsync();

        private async Task LoadCategoryNamesAsync() =>
            ViewBag.CategoryNames = (await MyCategoriesAsync()).Select(c => c.Name).ToList();

        private async Task<Category?> FindOrCreateCategoryAsync(string? name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name))
                return null;

            var userId = CurrentUserId;
            return await _context.Categories.FirstOrDefaultAsync(c => c.UserId == userId && c.Name.ToLower() == name.ToLower())
                ?? new Category { Name = name, UserId = userId };
        }
    }
}
