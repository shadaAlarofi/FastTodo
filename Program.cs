using FastTodo.Filters;
using FastTodo.Models;
using FastTodo.Resources;
using FastTodo.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()
    ));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<AdminSeeder>();

// اللغة: النصوص في Resources/SharedResource.ar.resx والمفتاح هو النص الإنجليزي نفسه
builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    // نبدّل لغة الواجهة فقط (UICulture)، وتبقى صيغة الأرقام والتواريخ ثابتة حتى لا يفشل قراءة تاريخ النموذج
    options.DefaultRequestCulture = new RequestCulture("en-US", "en");
    options.SupportedCultures = new List<CultureInfo> { new("en-US") };
    options.SupportedUICultures = new List<CultureInfo> { new("en"), new("ar") };
    options.RequestCultureProviders = new List<IRequestCultureProvider> { new CookieRequestCultureProvider() };
});

builder.Services
    .AddControllersWithViews(options =>
    {
        // كل طلب POST يجب أن يحمل رمز CSRF صالحًا، دون الاعتماد على تذكّر المبرمج لكتابة الـ attribute
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    })
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".FastTodo.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");
app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.UseSession();

using (var scope = app.Services.CreateScope())
{
    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();

    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
