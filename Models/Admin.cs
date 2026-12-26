using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models
{
    public class Admin
    {
        public int AdminId { get; set; }   // PK

        [MaxLength(100)]
        public string Name { get; set; } = "";

        [MaxLength(256)]
        public string Email { get; set; } = "";

        [MaxLength(256)]
        public string PasswordHash { get; set; } = "";

        public DateTime CreatedAt { get; set; }

        // 1 Admin -> Many Users
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
