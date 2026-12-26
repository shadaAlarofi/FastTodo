namespace FastTodo.Models.ViewModels
{
    public class UserViewModel
    {
        public int UserId { get; set; }      // معرّف المستخدم
        public string UserName { get; set; }  // اسم المستخدم
        public string Email { get; set; }     // البريد الإلكتروني
        public string Role { get; set; }      // الدور (User / Admin)
    }
}
