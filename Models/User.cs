using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models
{
    public class User
    {
        public int UserId { get; set; }

        [MaxLength(100)]
        public string UserName { get; set; } = "";

        [MaxLength(256)]
        public string Email { get; set; } = "";

        [MaxLength(256)]
        public string PasswordHash { get; set; } = "";

        public DateTime CreatedAt { get; set; }

        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
        public ICollection<Category> Categories { get; set; } = new List<Category>();
    }
}
