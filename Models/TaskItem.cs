using FastTodo.Models.Enums;
using System.ComponentModel.DataAnnotations;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

namespace FastTodo.Models
{
    public class TaskItem
    {
        [Key]
        public int TaskId { get; set; }

        [MaxLength(200)]
        public string Title { get; set; } = "";

        [MaxLength(2000)]
        public string Description { get; set; } = "";

        public TaskStatus Status { get; set; }
        public TaskPriority Priority { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        /// <summary>متأخرة: لم تكتمل وانتهى يوم استحقاقها. خاصية محسوبة لا تُخزن في قاعدة البيانات.</summary>
        public bool IsOverdue => Status == TaskStatus.Pending && DueDate.Date < DateTime.Today;
    }
}
