using FastTodo.Models.Enums;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

namespace FastTodo.Models.ViewModels
{
    /// <summary>معايير البحث القادمة من شريط الفلاتر، وتُستخدم للمستخدم والمدير والتصدير معًا.</summary>
    public class TaskQuery
    {
        public string? Search { get; set; }
        public TaskStatus? Status { get; set; }
        public TaskPriority? Priority { get; set; }
        public int? CategoryId { get; set; }
        public bool Overdue { get; set; }
        public string Sort { get; set; } = "due";
        public int Page { get; set; } = 1;

        public bool HasFilter => !string.IsNullOrWhiteSpace(Search) || Status != null || Priority != null || CategoryId != null || Overdue;

        public IQueryable<TaskItem> Apply(IQueryable<TaskItem> tasks)
        {
            if (!string.IsNullOrWhiteSpace(Search))
            {
                var text = Search.Trim();
                tasks = tasks.Where(t => t.Title.Contains(text) || t.Description.Contains(text));
            }
            if (Status != null) tasks = tasks.Where(t => t.Status == Status);
            if (Priority != null) tasks = tasks.Where(t => t.Priority == Priority);
            if (CategoryId != null) tasks = tasks.Where(t => t.CategoryId == CategoryId);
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

        /// <summary>قيم الرابط لصفحة معيّنة مع الاحتفاظ بالفلاتر الحالية.</summary>
        public Dictionary<string, string> Route(int page)
        {
            var route = new Dictionary<string, string> { ["page"] = page.ToString(), ["sort"] = Sort };
            if (!string.IsNullOrWhiteSpace(Search)) route["search"] = Search;
            if (Status != null) route["status"] = Status.ToString()!;
            if (Priority != null) route["priority"] = Priority.ToString()!;
            if (CategoryId != null) route["categoryId"] = CategoryId.ToString()!;
            if (Overdue) route["overdue"] = "true";
            return route;
        }
    }
}
