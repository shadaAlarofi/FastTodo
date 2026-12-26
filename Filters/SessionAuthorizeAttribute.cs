using FastTodo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FastTodo.Filters
{
    /// <summary>
    /// يحمي Controller كاملًا حسب الدور المحفوظ في الجلسة.
    /// يحل محل استدعاء IsAdmin() / CanAccessTasks() المكرر داخل كل action.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class SessionAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string? _role;

        public SessionAuthorizeAttribute(string? role = null) => _role = role;

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var session = context.HttpContext.Session;

            if (!session.IsSignedIn())
                context.Result = new RedirectToActionResult("Login", "Home", null);
            else if (_role != null && session.GetRole() != _role)
                context.Result = new RedirectToActionResult("AccessDenied", "Home", null);
        }
    }
}
