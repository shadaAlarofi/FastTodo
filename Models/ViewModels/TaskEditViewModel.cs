using System.ComponentModel.DataAnnotations;
using TaskStatus = FastTodo.Models.Enums.TaskStatus;

namespace FastTodo.Models.ViewModels
{
    public class TaskEditViewModel : TaskCreateViewModel
    {
        [Display(Name = "Status")]
        [EnumDataType(typeof(TaskStatus), ErrorMessage = "Invalid value")]
        public TaskStatus Status { get; set; }

        public static TaskEditViewModel From(TaskItem task) => new()
        {
            Title = task.Title,
            Description = task.Description,
            CategoryName = task.Category?.Name,
            Priority = task.Priority,
            Status = task.Status,
            DueDate = task.DueDate
        };

        /// <summary>التصنيف يُعالج في الـ Controller لأنه يحتاج قاعدة البيانات.</summary>
        public void ApplyTo(TaskItem task)
        {
            task.Title = Title.Trim();
            task.Description = Description?.Trim() ?? "";
            task.Priority = Priority;
            task.Status = Status;
            task.DueDate = DueDate!.Value;
            task.UpdatedAt = DateTime.Now;
        }
    }
}
