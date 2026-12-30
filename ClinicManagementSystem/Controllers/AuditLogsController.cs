using ClinicManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AuditLogsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const int PageSize = 50;

        public AuditLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? entityType, string? action, int page = 1)
        {
            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(entityType))
                query = query.Where(l => l.EntityType == entityType);

            if (!string.IsNullOrWhiteSpace(action))
                query = query.Where(l => l.Action == action);

            var totalCount = await query.CountAsync();

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewData["EntityTypes"] = await _context.AuditLogs
                .Select(l => l.EntityType).Distinct().OrderBy(e => e).ToListAsync();
            ViewData["Actions"] = await _context.AuditLogs
                .Select(l => l.Action).Distinct().OrderBy(a => a).ToListAsync();
            ViewData["SelectedEntityType"] = entityType;
            ViewData["SelectedAction"] = action;
            ViewData["Page"] = page;
            ViewData["TotalPages"] = (int)Math.Ceiling(totalCount / (double)PageSize);

            return View(logs);
        }
    }
}
