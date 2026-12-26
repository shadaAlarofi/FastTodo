using FastTodo.Models;

namespace FastTodo.Services
{
    /// <summary>
    /// يضيف سجل العملية إلى نفس DbContext، فيُحفظ مع العملية نفسها في SaveChanges واحد:
    /// إما أن ينجح الاثنان أو يفشل الاثنان.
    /// </summary>
    public class AuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _http;

        public AuditService(ApplicationDbContext context, IHttpContextAccessor http)
        {
            _context = context;
            _http = http;
        }

        public void Add(string action, string entityType, int? entityId = null, string? details = null, string? actor = null)
        {
            var http = _http.HttpContext;
            var session = http?.Session;

            _context.AuditLogs.Add(new AuditLog
            {
                Actor = Cut(actor ?? session?.GetName() ?? "-", 256)!,
                ActorRole = session?.GetRole() ?? "Guest",
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = Cut(details, 500),
                IpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.Now
            });
        }

        private static string? Cut(string? value, int max) =>
            value?.Length > max ? value[..max] : value;
    }
}
