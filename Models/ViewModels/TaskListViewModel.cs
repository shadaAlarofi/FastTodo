namespace FastTodo.Models.ViewModels
{
    public class TaskListViewModel
    {
        public PagedList<TaskItem> Tasks { get; init; } = new();
        public TaskQuery Query { get; init; } = new();
        public List<Category> Categories { get; init; } = new();
        public TaskStats Stats { get; init; } = new();
    }

    public class TaskStats
    {
        public int Total { get; init; }
        public int Pending { get; init; }
        public int Completed { get; init; }
        public int Overdue { get; init; }
        public int Percent => Total == 0 ? 0 : (int)Math.Round(100.0 * Completed / Total);
    }
}
