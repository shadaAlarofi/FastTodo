using FastTodo.Models;
using FastTodo.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Security.Cryptography;


public class HomeController : Controller
{

    private readonly ApplicationDbContext _context;
    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult GetStarted()
    {
        // لو المستخدم مسجّل دخول
        if (HttpContext.Session.GetInt32("UserId") != null)
            return RedirectToAction("Index", "User");

        // لو مش مسجّل
        return RedirectToAction("Register", "Home");
    }



    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // ❌ ممنوع التسجيل بإيميل Admin
        if (_context.Admins.Any(a => a.Email == model.Email))
        {
            ModelState.AddModelError("", "This email is reserved for admin");
            return View(model);
        }

        if (_context.Users.Any(u => u.Email == model.Email))
        {
            ModelState.AddModelError("", "Email already exists");
            return View(model);
        }

        var user = new User
        {
            UserName = model.UserName,
            Email = model.Email,
            PasswordHash = HashPassword(model.Password),
            CreatedAt = DateTime.Now
        };

        _context.Users.Add(user);
        _context.SaveChanges();

        HttpContext.Session.SetString("Role", "User");
        HttpContext.Session.SetInt32("UserId", user.UserId);

        return RedirectToAction("Index", "User");
    }



    // ================= LOGIN =================
    public IActionResult Login()
    {
        return View();
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        var hashed = HashPassword(model.Password);

        // 1️⃣ نحاول Admin أولاً
        // Admin أولاً
        var admin = _context.Admins
            .FirstOrDefault(a => a.Email == model.Email && a.PasswordHash == hashed);

        if (admin != null)
        {
            HttpContext.Session.SetString("Role", "Admin");
            HttpContext.Session.SetInt32("AdminId", admin.AdminId);
            return RedirectToAction("Dashboard", "Admin");
        }

        // User
        var user = _context.Users
            .FirstOrDefault(u => u.Email == model.Email && u.PasswordHash == hashed);

        if (user != null)
        {
            HttpContext.Session.SetString("Role", "User");
            HttpContext.Session.SetInt32("UserId", user.UserId);
            return RedirectToAction("Index", "User");
        }



        ModelState.AddModelError("", "Invalid email or password");
        return View(model);

    }


    // ================= LOGOUT =================
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    // ================= HELPERS =================
    private string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        return Convert.ToBase64String(sha.ComputeHash(bytes));
    }
}




