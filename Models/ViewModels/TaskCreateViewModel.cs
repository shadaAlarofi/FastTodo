using FastTodo.Models.Enums;

namespace Fast_Todo.Models.ViewModels
{
    
        public class TaskCreateViewModel
        {
            public string Title { get; set; }       // عنوان المهمة
            public string Description { get; set; } // وصف المهمة
            public TaskPriority Priority { get; set; } // أولوية المهمة
            public DateTime DueDate { get; set; }   // تاريخ الاستحقاق
        }
    }

