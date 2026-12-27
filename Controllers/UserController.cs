using FastTodo.Models;
using FastTodo.Models.Enums;
using FastTodo.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

public class UserController : Controller

{
    // ✅ يسمح لليوزر OR الأدمن
    // ✅ يسمح لليوزر أو الأدمن بالوصول للتاسكات
    private bool CanAccessTasks()
    {
        return HttpContext.Session.GetInt32("UserId") != null
            || HttpContext.Session.GetInt32("AdminId") != null;
    }




    private readonly ApplicationDbContext _context;

    // ✅ Constructor name MUST match controller name
    public UserController(ApplicationDbContext context)
    {
        _context = context;
    }

    // ================================
    //      INDEX - Your Tasks
    // ================================
    public IActionResult Index(TaskQuery query)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Login", "Home");

        var mine = _context.Tasks.Where(t => t.UserId == userId.Value);
        var today = DateTime.Today;

        return View(new TaskListViewModel
        {
            Query = query,
            Tasks = query.Apply(mine).ToList(),
            Categories = _context.Categories
                .Where(c => c.UserId == userId.Value)
                .OrderBy(c => c.Name)
                .ToList(),

            // The counters always cover all of the user's tasks, not the filtered ones
            Total = mine.Count(),
            Pending = mine.Count(t => t.Status == TaskStatus.Pending),
            Completed = mine.Count(t => t.Status == TaskStatus.Completed),
            Overdue = mine.Count(t => t.Status == TaskStatus.Pending && t.DueDate < today)
        });
    }

    // ================================
    //      DETAILS
    // ================================
    public IActionResult Details(int id)
    {
        if (!CanAccessTasks())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.FirstOrDefault(t => t.TaskId == id);
        if (task == null)
            return NotFound();

        return View(task);
    }



    // ================================
    //      CREATE - GET
    // ================================
    public IActionResult Create()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Home");

        ViewBag.Categories = new SelectList(
            _context.Categories.Where(c => c.UserId == userId.Value).ToList(),
            "CategoryId",
            "Name"
        );

        return View();
    }



    // ================================
    //      CREATE - POST
    // ================================


    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(TaskItem model, string categoryName)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Home");

        if (!ModelState.IsValid)
            return View(model);

        Category category = null;

        if (!string.IsNullOrWhiteSpace(categoryName))
        {
            categoryName = categoryName.Trim();

            category = _context.Categories.FirstOrDefault(c =>
                c.UserId == userId.Value &&
                c.Name.ToLower() == categoryName.ToLower());

            if (category == null)
            {
                category = new Category
                {
                    Name = categoryName,
                    UserId = userId.Value
                };

                _context.Categories.Add(category);
                _context.SaveChanges();
            }
        }

        model.UserId = userId.Value;
        model.CategoryId = category?.CategoryId;
        model.CreatedAt = DateTime.Now;
        model.UpdatedAt = DateTime.Now;
        model.Status = FastTodo.Models.Enums.TaskStatus.Pending;

        _context.Tasks.Add(model);
        _context.SaveChanges();

        return RedirectToAction("Index");
    }



    // ================================
    //      EDIT - GET
    // ================================
    public IActionResult Edit(int id)
    {
        if (!CanAccessTasks())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task == null)
            return NotFound();

        return View(task);
    }



    // ================================
    //      EDIT - POST
    // ================================
    [HttpPost]
    public IActionResult Edit(int id, TaskItem model)
    {
        if (!CanAccessTasks())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task == null)
            return NotFound();

        task.Title = model.Title;
        task.Description = model.Description;
        task.Priority = model.Priority;
        task.Status = model.Status;
        task.DueDate = model.DueDate;
        task.UpdatedAt = DateTime.Now;

        _context.SaveChanges();

        // Admin يرجع لـ AllTasks
        if (HttpContext.Session.GetString("Role") == "Admin")
            return RedirectToAction("AllTasks", "Admin");

        return RedirectToAction("Index");
    }


    // ================================
    //      DELETE - GET
    // ================================
    public IActionResult Delete(int id)
    {
        if (!CanAccessTasks())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task == null)
            return NotFound();

        return View(task);
    }



    // ================================
    //      DELETE - POST
    // ================================
    [HttpPost, ActionName("Delete")]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!CanAccessTasks())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task != null)
        {
            _context.Tasks.Remove(task);
            _context.SaveChanges();
        }

        if (HttpContext.Session.GetString("Role") == "Admin")
            return RedirectToAction("AllTasks", "Admin");

        return RedirectToAction("Index");
    }


    // ================================
    //      COMPLETED TASKS
    // ================================
    public IActionResult Completed()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Login", "Home");

        var tasks = _context.Tasks
            .Where(t => t.UserId == userId.Value && t.Status == FastTodo.Models.Enums.TaskStatus.Completed)
            .ToList();

        return View(tasks);
    }

    // ================================
    //      PENDING TASKS
    // ================================
    public IActionResult Pending()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Login", "Home");

        var tasks = _context.Tasks
            .Where(t => t.UserId == userId.Value && t.Status == FastTodo.Models.Enums.TaskStatus.Pending)
            .ToList();

        return View(tasks);
    }

    // ================================
    //      FILTER
    // ================================
    public IActionResult Filter(TaskStatus status)
    {
        return RedirectToAction("Index", new { status });
    }

    // ================================
    //      CHANGE STATUS
    // ================================
    public IActionResult ChangeStatus(int id, TaskStatus status)
    {
        if (!CanAccessTasks())   // ✅ بدل IsLoggedIn
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task != null)
        {
            task.Status = status;
            task.UpdatedAt = DateTime.Now;
            _context.SaveChanges();
        }
        return RedirectToAction("Index");
    }

}
