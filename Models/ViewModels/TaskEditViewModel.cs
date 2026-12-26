using FastTodo.Models.Enums;

namespace FastTodo.Models.ViewModels
{
    public class TaskEditViewModel
    {
        public int TaskId { get; set; }       // معرّف المهمة
        public string Title { get; set; }     // عنوان المهمة
        public string Description { get; set; } // وصف المهمة
        public TaskPriority Priority { get; set; } // أولوية المهمة
        public Enums.TaskStatus Status { get; set; }  // حالة المهمة
        public DateTime DueDate { get; set; }  // تاريخ الاستحقاق
    }
}
