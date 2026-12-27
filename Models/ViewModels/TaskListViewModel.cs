using FastTodo.Models.Enums;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

namespace FastTodo.Models.ViewModels
{
    // Data of the My Tasks page: counters, filter bar and the tasks that match it
    public class TaskListViewModel
    {
        public TaskQuery Query { get; set; } = new();
        public List<TaskItem> Tasks { get; set; } = new();
        public List<Category> Categories { get; set; } = new();

        public int Total { get; set; }
        public int Pending { get; set; }
        public int Completed { get; set; }
        public int Overdue { get; set; }

        public int Percent => Total == 0 ? 0 : (int)Math.Round(100.0 * Completed / Total);
    }

    // Search, filters and sort order, read from the page address
    public class TaskQuery
    {
        public string? Search { get; set; }
        public TaskStatus? Status { get; set; }
        public TaskPriority? Priority { get; set; }
        public int? CategoryId { get; set; }
        public bool Overdue { get; set; }
        public string? Sort { get; set; }

        public bool HasFilter => !string.IsNullOrWhiteSpace(Search)
            || Status != null || Priority != null || CategoryId != null || Overdue;

        public IQueryable<TaskItem> Apply(IQueryable<TaskItem> tasks)
        {
            if (!string.IsNullOrWhiteSpace(Search))
            {
                var text = Search.Trim().ToLower();
                tasks = tasks.Where(t => t.Title.ToLower().Contains(text)
                    || t.Description.ToLower().Contains(text));
            }

            if (Status != null)
                tasks = tasks.Where(t => t.Status == Status);

            if (Priority != null)
                tasks = tasks.Where(t => t.Priority == Priority);

            if (CategoryId != null)
                tasks = tasks.Where(t => t.CategoryId == CategoryId);

            if (Overdue)
            {
                var today = DateTime.Today;
                tasks = tasks.Where(t => t.Status == TaskStatus.Pending && t.DueDate < today);
            }

            return Sort switch
            {
                "priority" => tasks.OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate),
                "newest" => tasks.OrderByDescending(t => t.CreatedAt),
                "title" => tasks.OrderBy(t => t.Title),
                _ => tasks.OrderBy(t => t.Status).ThenBy(t => t.DueDate)
            };
        }
    }
}
