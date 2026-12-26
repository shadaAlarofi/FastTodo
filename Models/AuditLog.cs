using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models
{
    /// <summary>سجل العمليات. لا يرتبط بمفتاح أجنبي حتى يبقى السجل بعد حذف المستخدم.</summary>
    public class AuditLog
    {
        public int AuditLogId { get; set; }

        [MaxLength(256)]
        public string Actor { get; set; } = "";

        [MaxLength(20)]
        public string ActorRole { get; set; } = "";

        [MaxLength(50)]
        public string Action { get; set; } = "";

        [MaxLength(50)]
        public string EntityType { get; set; } = "";

        public int? EntityId { get; set; }

        [MaxLength(500)]
        public string? Details { get; set; }

        [MaxLength(45)]
        public string? IpAddress { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
