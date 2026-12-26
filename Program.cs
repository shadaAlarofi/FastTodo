using FastTodo.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

string HashPassword(string password)
{
    using var sha = SHA256.Create();
    var bytes = Encoding.UTF8.GetBytes(password);
    return Convert.ToBase64String(sha.ComputeHash(bytes));
}


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()
    ));
// MVC
builder.Services.AddControllersWithViews();

// Session
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Cookie + Session
app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.Lax
});

app.UseSession();   // ✔ تبقى فقط هذه النسخة (الصحيحة)

// Admin Seeding
// Admin Seeding
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // Admin 1
    if (!db.Admins.Any(a => a.Email == "shada@admin.com"))
    {
        db.Admins.Add(new Admin
        {
            Name = "shada",
            Email = "shada@admin.com",
            PasswordHash = HashPassword("123456"),
            CreatedAt = DateTime.Now
        });
    }

    // Admin 2
    if (!db.Admins.Any(a => a.Email == "monya@gmail.com"))
    {
        db.Admins.Add(new Admin
        {
            Name = "monya",
            Email = "monya@gmail.com",
            PasswordHash = HashPassword("7777"),
            CreatedAt = DateTime.Now
        });
    }

    db.SaveChanges();
}





app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
