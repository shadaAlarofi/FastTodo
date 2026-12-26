
using FastTodo.Models.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FastTodo.Models
{
    public class TaskItem
    {
        [Key]
        public int TaskId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        public string Title { get; set; }

        public string Description { get; set; }

        public Enums.TaskStatus Status { get; set; }

        [Required]
        public Enums.TaskPriority Priority { get; set; }

        [Required(ErrorMessage = "Due Date required")]
        public DateTime DueDate { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }

        [ValidateNever]
        public User User { get; set; }

        // Category Relationship
        public int? CategoryId { get; set; }

        [ValidateNever]
        public Category Category { get; set; }
    }
}
