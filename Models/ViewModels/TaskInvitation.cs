
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FastTodo.Models
{
    public class TaskInvitation
    {
        [Key]
        public int InvitationId { get; set; }

        [Required]
        public int TaskId { get; set; }

        [ForeignKey("TaskId")]
        [ValidateNever]
        public TaskItem Task { get; set; }

        [Required]
        public int InvitedUserId { get; set; }

        [ForeignKey("InvitedUserId")]
        [ValidateNever]
        public User InvitedUser { get; set; }

        [Required]
        public int InvitedByUserId { get; set; }

        [ForeignKey("InvitedByUserId")]
        [ValidateNever]
        public User InvitedByUser { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
