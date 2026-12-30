namespace ClinicManagementSystem.Models
{
    // Append-only trail of sensitive actions (create/update/delete/status changes,
    // login) for accountability. Written by AuditService, never edited afterwards.
    public class AuditLog
    {
        public int Id { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string? UserId { get; set; }

        public string UserName { get; set; } = "نظام";

        // e.g. "Create", "Update", "Delete", "StatusChange", "Login", "Logout"
        public string Action { get; set; } = string.Empty;

        // e.g. "Patient", "Appointment", "Invoice", "User"
        public string EntityType { get; set; } = string.Empty;

        public string? EntityId { get; set; }

        public string? Details { get; set; }

        public string? IpAddress { get; set; }
    }
}
