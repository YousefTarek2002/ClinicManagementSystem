using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var model = new DashboardViewModel
            {
                TotalPatients = await _context.Patients.CountAsync(p => p.IsActive),
                TotalDoctors = await _context.Employees.CountAsync(e => e.IsActive && e.Role == EmployeeRole.Doctor),
                TodayAppointmentsCount = await _context.Appointments
                    .CountAsync(a => a.AppointmentDateTime.Date == today),
                TodayAppointments = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .Where(a => a.AppointmentDateTime.Date == today)
                    .OrderBy(a => a.AppointmentDateTime)
                    .ToListAsync(),
                UnpaidInvoicesCount = await _context.Invoices
                    .CountAsync(i => i.Status == InvoiceStatus.Unpaid || i.Status == InvoiceStatus.PartiallyPaid)
            };

            var invoices = await _context.Invoices
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .Where(i => i.InvoiceDate >= monthStart)
                .ToListAsync();

            model.MonthRevenue = invoices.Sum(i => i.TotalPaid);

            var allOpenInvoices = await _context.Invoices
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .Where(i => i.Status != InvoiceStatus.Cancelled)
                .ToListAsync();

            model.OutstandingBalance = allOpenInvoices.Sum(i => i.Balance);

            return View(model);
        }

        public IActionResult Privacy() => View();

        [AllowAnonymous]
        public IActionResult Error() => View();
    }
}
