using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _auditService;

        public EmployeesController(ApplicationDbContext context, AuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<IActionResult> Index(EmployeeRole? role)
        {
            var query = _context.Employees.AsQueryable();
            if (role.HasValue) query = query.Where(e => e.Role == role.Value);

            ViewData["RoleFilter"] = role;
            var employees = await query.OrderBy(e => e.Role).ThenBy(e => e.FullName).ToListAsync();
            return View(employees);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var employee = await _context.Employees
                .Include(e => e.Appointments)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (employee == null) return NotFound();
            return View(employee);
        }

        public IActionResult Create() => View(new Employee());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee)
        {
            if (employee.Role != EmployeeRole.Doctor)
            {
                ModelState.Remove(nameof(Employee.Specialization));
                ModelState.Remove(nameof(Employee.ConsultationFee));
            }

            if (!ModelState.IsValid) return View(employee);

            employee.IsActive = true;
            _context.Add(employee);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "Employee", employee.Id.ToString(),
                $"إضافة موظف جديد: {employee.FullName} ({employee.Role})");

            TempData["Success"] = "تم إضافة الموظف بنجاح";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();
            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Employee employee)
        {
            if (id != employee.Id) return NotFound();

            if (employee.Role != EmployeeRole.Doctor)
            {
                ModelState.Remove(nameof(Employee.Specialization));
                ModelState.Remove(nameof(Employee.ConsultationFee));
            }

            if (!ModelState.IsValid) return View(employee);

            var existing = await _context.Employees.FindAsync(id);
            if (existing == null) return NotFound();

            existing.FullName = employee.FullName;
            existing.Role = employee.Role;
            existing.Specialization = employee.Role == EmployeeRole.Doctor ? employee.Specialization : null;
            existing.LicenseNumber = employee.Role == EmployeeRole.Doctor ? employee.LicenseNumber : null;
            existing.ConsultationFee = employee.Role == EmployeeRole.Doctor ? employee.ConsultationFee : null;
            existing.PhoneNumber = employee.PhoneNumber;
            existing.Email = employee.Email;
            existing.HireDate = employee.HireDate;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Update", "Employee", existing.Id.ToString(), $"تحديث بيانات الموظف: {existing.FullName}");

            TempData["Success"] = "تم تحديث بيانات الموظف";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            employee.IsActive = !employee.IsActive;
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(employee.IsActive ? "Activate" : "Deactivate", "Employee",
                employee.Id.ToString(), $"{(employee.IsActive ? "تفعيل" : "تعطيل")} الموظف: {employee.FullName}");

            return RedirectToAction(nameof(Index));
        }
    }
}
