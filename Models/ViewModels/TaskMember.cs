
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FastTodo.Models
{
    public class TaskMember
    {
        [Key]
        public int TaskMemberId { get; set; }

        [Required]
        public int TaskId { get; set; }

        [ForeignKey("TaskId")]
        [ValidateNever]
        public TaskItem Task { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        [ValidateNever]
        public User User { get; set; }

        public DateTime JoinedAt { get; set; } = DateTime.Now;
    }
}
