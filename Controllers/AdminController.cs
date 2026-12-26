using FastTodo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    // ✅ تحقق الأدمن (سيشن فقط)
    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Role") == "Admin"
            && HttpContext.Session.GetInt32("AdminId") != null;
    }

    // ================= DASHBOARD =================
    public IActionResult Dashboard()
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var adminId = HttpContext.Session.GetInt32("AdminId");
        var admin = _context.Admins.FirstOrDefault(a => a.AdminId == adminId);

        ViewBag.AdminName = admin?.Name;
        ViewBag.UserCount = _context.Users.Count();
        ViewBag.TaskCount = _context.Tasks.Count();

        return View();
    }

    // ================= USERS =================
    public IActionResult Users()
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        return View(_context.Users.ToList());
    }

    public IActionResult UserDetails(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var user = _context.Users
            .Include(u => u.Tasks)
            .FirstOrDefault(u => u.UserId == id);

        if (user == null)
            return NotFound();

        return View(user);
    }

    // ================= DELETE USER =================
    public IActionResult DeleteUser(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var user = _context.Users.FirstOrDefault(u => u.UserId == id);
        if (user == null)
            return NotFound();

        return View(user);
    }

    [HttpPost, ActionName("DeleteUser")]
    public IActionResult DeleteUserConfirmed(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var user = _context.Users.Find(id);
        if (user != null)
        {
            _context.Users.Remove(user);
            _context.SaveChanges();
        }

        return RedirectToAction("Users");
    }

    // ================= ALL TASKS =================
    public IActionResult AllTasks()
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var tasks = _context.Tasks
            .Include(t => t.User)
            .ToList();

        return View(tasks);
    }
    // ================= TASK DETAILS =================
    public IActionResult TaskDetails(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks
            .Include(t => t.User)
            .FirstOrDefault(t => t.TaskId == id);

        if (task == null)
            return NotFound();

        return View(task); // Views/Admin/TaskDetails.cshtml
    }

    // ================= EDIT TASK =================
    public IActionResult EditTask(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task == null)
            return NotFound();

        return View(task); // Views/Admin/EditTask.cshtml
    }

    [HttpPost]
    public IActionResult EditTask(int id, TaskItem model)
    {
        if (!IsAdmin())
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
        return RedirectToAction("AllTasks");
    }

    // ================= DELETE TASK =================
    public IActionResult DeleteTask(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks
            .Include(t => t.User)
            .FirstOrDefault(t => t.TaskId == id);

        if (task == null)
            return NotFound();

        return View(task); // Views/Admin/DeleteTask.cshtml
    }

    [HttpPost, ActionName("DeleteTask")]
    public IActionResult DeleteTaskConfirmed(int id)
    {
        if (!IsAdmin())
            return RedirectToAction("AccessDenied", "Home");

        var task = _context.Tasks.Find(id);
        if (task != null)
        {
            _context.Tasks.Remove(task);
            _context.SaveChanges();
        }

        return RedirectToAction("AllTasks");
    }

}
