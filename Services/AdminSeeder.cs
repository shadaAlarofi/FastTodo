using FastTodo.Models;
using Microsoft.EntityFrameworkCore;

namespace FastTodo.Services
{
    /// <summary>
    /// ينشئ حساب المدير من الإعدادات (User Secrets أو متغيرات البيئة) بدل كلمات مرور مكتوبة في الكود.
    /// dotnet user-secrets set "SeedAdmin:Password" "كلمة-مرور-قوية"
    /// </summary>
    public class AdminSeeder
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwords;
        private readonly IConfiguration _config;
        private readonly ILogger<AdminSeeder> _logger;

        public AdminSeeder(ApplicationDbContext context, PasswordService passwords, IConfiguration config, ILogger<AdminSeeder> logger)
        {
            _context = context;
            _passwords = passwords;
            _config = config;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            var email = _config["SeedAdmin:Email"]?.Trim().ToLowerInvariant();
            var password = _config["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                if (!await _context.Admins.AnyAsync(a => a.PasswordHash != PasswordService.LockedHash))
                    _logger.LogWarning("No usable administrator account. Set SeedAdmin:Password (user-secrets or environment) and restart.");
                return;
            }

            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Email == email);
            if (admin == null)
            {
                _context.Admins.Add(new Admin
                {
                    Name = _config["SeedAdmin:Name"] ?? "Administrator",
                    Email = email,
                    PasswordHash = _passwords.Hash(password),
                    CreatedAt = DateTime.Now
                });
            }
            else if (admin.PasswordHash == PasswordService.LockedHash)
            {
                admin.PasswordHash = _passwords.Hash(password);
            }

            await _context.SaveChangesAsync();
        }
    }
}
