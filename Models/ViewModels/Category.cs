
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FastTodo.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        public string Name { get; set; }
        public string? Description { get; set; }
        public int UserId { get; set; }

        [ValidateNever]
        public User User { get; set; }

        [ValidateNever]
        public ICollection<TaskItem> Tasks { get; set; }
            = new List<TaskItem>();


    }
}
