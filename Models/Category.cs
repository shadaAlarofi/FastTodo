using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }

        [Display(Name = "Category name")]
        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, ErrorMessage = "{0} is too long")]
        public string Name { get; set; } = "";

        [Display(Name = "Description")]
        [StringLength(500, ErrorMessage = "{0} is too long")]
        public string? Description { get; set; }

        public int UserId { get; set; }

        [ValidateNever]
        public User User { get; set; } = null!;

        [ValidateNever]
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
