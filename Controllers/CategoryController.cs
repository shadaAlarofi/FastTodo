
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using FastTodo.Models;
using System.Linq;

namespace FastTodo.Controllers
{
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // عرض التصنيفات
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var categories = _context.Categories
                .Where(c => c.UserId == userId.Value)
                .ToList();

            return View(categories);
        }
        public IActionResult Details(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var category = _context.Categories
    .Include(c => c.Tasks)
    .FirstOrDefault(c =>
        c.CategoryId == id &&
        c.UserId == userId.Value);

            if (category == null)
                return NotFound();

            return View(category);
        }
    }
}