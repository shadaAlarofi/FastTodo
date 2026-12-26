namespace FastTodo.Models
{
    public class Admin
    {
        public int AdminId { get; set; }   // PK
        public string Name { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public DateTime CreatedAt { get; set; }
        // 1 Admin -> Many Users
        public ICollection<User> Users { get; set; }
    }
}
