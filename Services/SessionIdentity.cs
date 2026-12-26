namespace FastTodo.Services
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }

    /// <summary>مكان واحد لقراءة وكتابة بيانات الجلسة بدل تكرار المفاتيح النصية في كل Controller.</summary>
    public static class SessionIdentity
    {
        public static void SignIn(this ISession session, string role, int id, string name)
        {
            session.Clear();   // يمنع بقاء هوية Admin قديمة بعد الدخول كمستخدم والعكس
            session.SetString("Role", role);
            session.SetInt32(role == Roles.Admin ? "AdminId" : "UserId", id);
            session.SetString("Name", name);
        }

        public static string? GetRole(this ISession session) => session.GetString("Role");
        public static string GetName(this ISession session) => session.GetString("Name") ?? "";
        public static bool IsSignedIn(this ISession session) => session.GetRole() != null;

        /// <summary>رقم صاحب الجلسة الحالي. يُستدعى بعد مرور SessionAuthorize فقط.</summary>
        public static int GetCurrentId(this ISession session) =>
            session.GetInt32(session.GetRole() == Roles.Admin ? "AdminId" : "UserId")
            ?? throw new InvalidOperationException("No signed-in account in session.");
    }
}
