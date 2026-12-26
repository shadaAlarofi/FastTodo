namespace FastTodo.Models.ViewModels
{
    /// <summary>ما يحتاجه جدول المستخدمين فقط، دون تمرير PasswordHash إلى الواجهة.</summary>
    public class UserViewModel
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public int TaskCount { get; set; }
    }
}
