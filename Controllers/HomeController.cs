using FastTodo.Filters;
using FastTodo.Models;
using FastTodo.Models.ViewModels;
using FastTodo.Resources;
using FastTodo.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace FastTodo.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwords;
        private readonly AuditService _audit;
        private readonly IStringLocalizer<SharedResource> _text;

        public HomeController(ApplicationDbContext context, PasswordService passwords, AuditService audit, IStringLocalizer<SharedResource> text)
        {
            _context = context;
            _passwords = passwords;
            _audit = audit;
            _text = text;
        }

        public IActionResult Index() => View();
        public IActionResult About() => View();
        public IActionResult Privacy() => View();
        public IActionResult AccessDenied() => View();

        // ================= REGISTER =================
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = Normalize(model.Email);

            // رسالة واحدة للحالتين حتى لا تكشف الصفحة أي بريد يخص مديرًا
            if (await _context.Admins.AnyAsync(a => a.Email == email) || await _context.Users.AnyAsync(u => u.Email == email))
            {
                ModelState.AddModelError(nameof(model.Email), _text["Email already exists"]);
                return View(model);
            }

            var user = new User
            {
                UserName = model.UserName.Trim(),
                Email = email,
                PasswordHash = _passwords.Hash(model.Password),
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            _audit.Add("Register", nameof(User), null, email, actor: user.UserName);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException) when (_context.Users.AsNoTracking().Any(u => u.Email == email))
            {
                // تسجيلان متزامنان بنفس البريد: الفهرس الفريد يرفض الثاني
                ModelState.AddModelError(nameof(model.Email), _text["Email already exists"]);
                return View(model);
            }

            HttpContext.Session.SignIn(Roles.User, user.UserId, user.UserName);
            return RedirectToAction("Index", "User");
        }

        // ================= LOGIN =================
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = Normalize(model.Email);

            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Email == email);
            if (admin != null && _passwords.Verify(admin.PasswordHash, model.Password, out var upgradeAdmin))
            {
                if (upgradeAdmin) admin.PasswordHash = _passwords.Hash(model.Password);
                HttpContext.Session.SignIn(Roles.Admin, admin.AdminId, admin.Name);
                _audit.Add("Login", nameof(Admin), admin.AdminId);
                await _context.SaveChangesAsync();
                return RedirectToAction("Dashboard", "Admin");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null && _passwords.Verify(user.PasswordHash, model.Password, out var upgradeUser))
            {
                if (upgradeUser) user.PasswordHash = _passwords.Hash(model.Password);
                HttpContext.Session.SignIn(Roles.User, user.UserId, user.UserName);
                _audit.Add("Login", nameof(User), user.UserId);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "User");
            }

            _audit.Add("LoginFailed", nameof(User), null, null, actor: email);
            await _context.SaveChangesAsync();

            ModelState.AddModelError("", _text["Invalid email or password"]);
            return View(model);
        }

        // ================= LOGOUT =================
        [HttpPost, SessionAuthorize]
        public async Task<IActionResult> Logout()
        {
            _audit.Add("Logout", HttpContext.Session.GetRole()!, HttpContext.Session.GetCurrentId());
            await _context.SaveChangesAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ================= LANGUAGE =================
        [HttpPost]
        public IActionResult SetLanguage(string lang, string? returnUrl)
        {
            lang = lang == "ar" ? "ar" : "en";
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("en-US", lang)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax });

            // LocalRedirect يمنع تحويل الزائر إلى موقع خارجي عبر returnUrl
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
        }

        // ================= ERRORS =================
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [IgnoreAntiforgeryToken]
        public IActionResult Error() => View("StatusPage", 500);

        [IgnoreAntiforgeryToken]
        public IActionResult StatusPage(int code)
        {
            // تُفتح فقط من UseStatusCodePagesWithReExecute، أما كتابتها في المتصفح مباشرة فتعطي 404
            if (HttpContext.Features.Get<IStatusCodeReExecuteFeature>() == null)
                code = Response.StatusCode = 404;
            return View(code);
        }

        private static string Normalize(string email) => email.Trim().ToLowerInvariant();
    }
}
