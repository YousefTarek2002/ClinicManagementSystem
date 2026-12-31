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
            var tomorrow = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);

            var model = new DashboardViewModel
            {
                TotalPatients = await _context.Patients
                    .CountAsync(p => p.IsActive),

                TotalDoctors = await _context.Employees
                    .CountAsync(e => e.IsActive && e.Role == EmployeeRole.Doctor),

                TodayAppointmentsCount = await _context.Appointments
                    .CountAsync(a => a.AppointmentDateTime >= today
                                     && a.AppointmentDateTime < tomorrow),

                TodayAppointments = await _context.Appointments
                    .AsNoTracking()
                    .Where(a => a.AppointmentDateTime >= today
                                && a.AppointmentDateTime < tomorrow)
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .OrderBy(a => a.AppointmentDateTime)
                    .ToListAsync(),

                UnpaidInvoicesCount = await _context.Invoices
                    .CountAsync(i => i.Status == InvoiceStatus.Unpaid
                                     || i.Status == InvoiceStatus.PartiallyPaid)
            };

            // Keep the existing dashboard definition: payments received against
            // invoices dated in the current month, including the existing status behavior.
            model.MonthRevenue = await _context.Invoices
                .Where(i => i.InvoiceDate >= monthStart
                            && i.InvoiceDate < nextMonthStart)
                .Select(i => i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m)
                .SumAsync();

            // Calculate each invoice balance in SQL instead of loading every
            // invoice, item, and payment into application memory.
            model.OutstandingBalance = await _context.Invoices
                .Where(i => i.Status != InvoiceStatus.Cancelled)
                .Select(i =>
                    (i.Items.Sum(item => (decimal?)(item.Quantity * item.UnitPrice)) ?? 0m)
                    - (i.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m))
                .SumAsync();

            return View(model);
        }

        public IActionResult Privacy() => View();

        [AllowAnonymous]
        public IActionResult Error() => View();
    }
}