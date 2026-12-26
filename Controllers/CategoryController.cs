using FastTodo.Filters;
using FastTodo.Models;
using FastTodo.Resources;
using FastTodo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace FastTodo.Controllers
{
    [SessionAuthorize(Roles.User)]
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;
        private readonly IStringLocalizer<SharedResource> _text;

        public CategoryController(ApplicationDbContext context, AuditService audit, IStringLocalizer<SharedResource> text)
        {
            _context = context;
            _audit = audit;
            _text = text;
        }

        private IQueryable<Category> MyCategories =>
            _context.Categories.Where(c => c.UserId == HttpContext.Session.GetCurrentId());

        private Task<Category?> FindMineAsync(int id) =>
            MyCategories.Include(c => c.Tasks).FirstOrDefaultAsync(c => c.CategoryId == id);

        public async Task<IActionResult> Index() =>
            View(await MyCategories.Include(c => c.Tasks).OrderBy(c => c.Name).AsNoTracking().ToListAsync());

        public async Task<IActionResult> Details(int id)
        {
            var category = await FindMineAsync(id);
            return category == null ? NotFound() : View(category);
        }

        public IActionResult Create() => View(new Category());

        [HttpPost]
        public async Task<IActionResult> Create([Bind("Name,Description")] Category model)
        {
            await CheckNameAsync(model.Name, 0);
            if (!ModelState.IsValid)
                return View(model);

            _context.Categories.Add(new Category
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                UserId = HttpContext.Session.GetCurrentId()
            });
            _audit.Add("Create", nameof(Category), null, model.Name);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Category saved"].Value;
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var category = await FindMineAsync(id);
            return category == null ? NotFound() : View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Name,Description")] Category model)
        {
            var category = await FindMineAsync(id);
            if (category == null)
                return NotFound();

            await CheckNameAsync(model.Name, id);
            if (!ModelState.IsValid)
                return View(model);

            category.Name = model.Name.Trim();
            category.Description = model.Description?.Trim();
            _audit.Add("Edit", nameof(Category), id, category.Name);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Category saved"].Value;
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var category = await FindMineAsync(id);
            return category == null ? NotFound() : View(category);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await FindMineAsync(id);
            if (category == null)
                return NotFound();

            // المهام محمّلة مع التصنيف (Include)، فيضع EF القيمة CategoryId = null لها ولا تُحذف
            _context.Categories.Remove(category);
            _audit.Add("Delete", nameof(Category), id, category.Name);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Category deleted"].Value;
            return RedirectToAction("Index");
        }

        private async Task CheckNameAsync(string? name, int exceptId)
        {
            name = name?.Trim().ToLower();
            if (!string.IsNullOrEmpty(name) && await MyCategories.AnyAsync(c => c.CategoryId != exceptId && c.Name.ToLower() == name))
                ModelState.AddModelError(nameof(Category.Name), _text["This category already exists"]);
        }
    }
}
