using FastTodo.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models.ViewModels
{
    /// <summary>
    /// حقول النموذج فقط. كان الأصل يربط الـ Entity مباشرة، فيستطيع المرسل إضافة حقول
    /// غير ظاهرة في الصفحة مثل TaskId (over-posting).
    /// </summary>
    public class TaskCreateViewModel
    {
        [Display(Name = "Title")]
        [Required(ErrorMessage = "{0} is required")]
        [StringLength(200, ErrorMessage = "{0} is too long")]
        public string Title { get; set; } = "";

        [Display(Name = "Description")]
        [StringLength(2000, ErrorMessage = "{0} is too long")]
        public string? Description { get; set; }

        [Display(Name = "Category")]
        [StringLength(100, ErrorMessage = "{0} is too long")]
        public string? CategoryName { get; set; }

        [Display(Name = "Priority")]
        [EnumDataType(typeof(TaskPriority), ErrorMessage = "Invalid value")]
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        [Display(Name = "Due date")]
        [Required(ErrorMessage = "{0} is required")]
        [DataType(DataType.Date)]
        public DateTime? DueDate { get; set; }
    }
}
