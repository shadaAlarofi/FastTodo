using FastTodo.Filters;
using FastTodo.Models;
using FastTodo.Models.ViewModels;
using FastTodo.Resources;
using FastTodo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace FastTodo.Controllers
{
    /// <summary>إعدادات الحساب المشتركة بين المستخدم والمدير.</summary>
    [SessionAuthorize]
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwords;
        private readonly AuditService _audit;
        private readonly IStringLocalizer<SharedResource> _text;

        public AccountController(ApplicationDbContext context, PasswordService passwords, AuditService audit, IStringLocalizer<SharedResource> text)
        {
            _context = context;
            _passwords = passwords;
            _audit = audit;
            _text = text;
        }

        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var id = HttpContext.Session.GetCurrentId();
            var isAdmin = HttpContext.Session.GetRole() == Roles.Admin;
            var admin = isAdmin ? await _context.Admins.FindAsync(id) : null;
            var user = isAdmin ? null : await _context.Users.FindAsync(id);

            var currentHash = admin?.PasswordHash ?? user?.PasswordHash;
            if (currentHash == null)
                return NotFound();

            if (!_passwords.Verify(currentHash, model.CurrentPassword, out _))
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), _text["Current password is incorrect"]);
                return View(model);
            }

            var newHash = _passwords.Hash(model.NewPassword);
            if (admin != null) admin.PasswordHash = newHash;
            else user!.PasswordHash = newHash;

            _audit.Add("ChangePassword", HttpContext.Session.GetRole()!, id);
            await _context.SaveChangesAsync();

            TempData["Message"] = _text["Password changed"].Value;
            return isAdmin ? RedirectToAction("Dashboard", "Admin") : RedirectToAction("Index", "User");
        }
    }
}
