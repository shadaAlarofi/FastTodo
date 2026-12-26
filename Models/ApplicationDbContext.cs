using Microsoft.EntityFrameworkCore;

namespace FastTodo.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // منع تكرار البريد يُفرض في قاعدة البيانات، فلا يكفي طلبان متزامنان لتجاوزه
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Admin>().HasIndex(a => a.Email).IsUnique();
            modelBuilder.Entity<Category>().HasIndex(c => new { c.UserId, c.Name }).IsUnique();

            // الأعمدة المستخدمة في الفلترة والترتيب
            modelBuilder.Entity<TaskItem>().HasIndex(t => new { t.UserId, t.Status, t.DueDate });
            modelBuilder.Entity<AuditLog>().HasIndex(l => l.CreatedAt);
        }
    }
}
