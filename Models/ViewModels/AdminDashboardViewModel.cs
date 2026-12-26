namespace FastTodo.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int UserCount { get; init; }
        public TaskStats Tasks { get; init; } = new();
        public List<AuditLog> RecentActivity { get; init; } = new();
    }
}
