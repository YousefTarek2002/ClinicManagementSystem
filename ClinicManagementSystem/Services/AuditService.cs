using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;

namespace ClinicManagementSystem.Services
{
    // Thin wrapper controllers call after a sensitive write succeeds.
    // Scoped per-request so it shares the same DbContext/transaction as the
    // calling controller; failures here are logged but never block the request.
    public class AuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AuditService> _logger;

        public AuditService(
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor,
            ILogger<AuditService> logger)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task LogAsync(string action, string entityType, string? entityId, string? details = null)
        {
            try
            {
                var httpContext = _httpContextAccessor.HttpContext;
                var user = httpContext?.User;

                var log = new AuditLog
                {
                    Timestamp = DateTime.Now,
                    UserId = user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    UserName = user?.Identity?.IsAuthenticated == true
                        ? (user.Identity!.Name ?? "غير معروف")
                        : "نظام",
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    Details = details,
                    IpAddress = httpContext?.Connection?.RemoteIpAddress?.ToString()
                };

                _context.AuditLogs.Add(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Auditing must never break the primary operation it's recording.
                _logger.LogError(ex, "فشل تسجيل سجل التدقيق لـ {Action} على {EntityType}/{EntityId}",
                    action, entityType, entityId);
            }
        }
    }
}
