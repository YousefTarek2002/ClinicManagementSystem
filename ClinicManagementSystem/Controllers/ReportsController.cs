using ClinicManagementSystem.Data;
using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class ReportsController : Controller
    {
        private const int MonthsBack = 6;

        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var rangeStart = monthStart.AddMonths(-(MonthsBack - 1));

            var model = new ReportsViewModel();

            // --- Revenue & new-patient trend, one point per month -----------
            for (var m = rangeStart; m <= monthStart; m = m.AddMonths(1))
            {
                var nextMonth = m.AddMonths(1);

                model.MonthLabels.Add($"{MonthName(m.Month)} {m.Year}");

                var revenue = await _context.Payments
                    .Where(p => p.PaymentDate >= m && p.PaymentDate < nextMonth)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m;
                model.RevenueSeries.Add(revenue);

                var newPatients = await _context.Patients
                    .CountAsync(p => p.RegisteredOn >= m && p.RegisteredOn < nextMonth);
                model.NewPatientsSeries.Add(newPatients);
            }

            // --- Appointment mix over the same window ------------------------
            var statusCounts = await _context.Appointments
                .Where(a => a.AppointmentDateTime >= rangeStart)
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var status in Enum.GetValues<AppointmentStatus>())
            {
                model.AppointmentStatusLabels.Add(status.GetDisplayName());
                model.AppointmentStatusSeries.Add(statusCounts.FirstOrDefault(s => s.Status == status)?.Count ?? 0);
            }

            // --- Top 5 doctors by appointment volume --------------------------
            var doctorGroups = await _context.Appointments
                .Where(a => a.AppointmentDateTime >= rangeStart)
                .GroupBy(a => a.DoctorId)
                .Select(g => new
                {
                    DoctorId = g.Key,
                    Count = g.Count(),
                    Completed = g.Count(a => a.Status == AppointmentStatus.Completed)
                })
                .OrderByDescending(g => g.Count)
                .Take(5)
                .ToListAsync();

            var doctorIds = doctorGroups.Select(g => g.DoctorId).ToList();

            var doctors = await _context.Employees
                .Where(e => doctorIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id);

            var revenueByDoctor = await _context.Invoices
                .Where(i => i.AppointmentId != null
                            && i.InvoiceDate >= rangeStart
                            && i.Status != InvoiceStatus.Cancelled
                            && doctorIds.Contains(i.Appointment!.DoctorId))
                .GroupBy(i => i.Appointment!.DoctorId)
                .Select(g => new
                {
                    DoctorId = g.Key,
                    Revenue = g.SelectMany(i => i.Payments).Sum(p => (decimal?)p.Amount) ?? 0m
                })
                .ToListAsync();

            foreach (var g in doctorGroups)
            {
                doctors.TryGetValue(g.DoctorId, out var doctor);
                model.TopDoctors.Add(new DoctorPerformanceRow
                {
                    DoctorName = doctor?.FullName ?? "—",
                    Specialization = doctor?.Specialization,
                    AppointmentsCount = g.Count,
                    CompletedCount = g.Completed,
                    Revenue = revenueByDoctor.FirstOrDefault(r => r.DoctorId == g.DoctorId)?.Revenue ?? 0m
                });
            }

            // --- Headline numbers ---------------------------------------------
            model.TotalPatients = await _context.Patients.CountAsync(p => p.IsActive);

            model.TotalAppointmentsThisMonth = await _context.Appointments
                .CountAsync(a => a.AppointmentDateTime >= monthStart && a.AppointmentDateTime < monthStart.AddMonths(1));

            model.TotalRevenueThisMonth = await _context.Payments
                .Where(p => p.PaymentDate >= monthStart && p.PaymentDate < monthStart.AddMonths(1))
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            model.TotalOutstanding = await _context.Invoices
                .Where(i => i.Status != InvoiceStatus.Cancelled)
                .Select(i =>
                    (i.Items.Sum(item => (decimal?)(item.Quantity * item.UnitPrice)) ?? 0m)
                    - (i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m))
                .SumAsync();

            return View(model);
        }

        private static readonly string[] Months =
            { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
              "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" };

        private static string MonthName(int month) => Months[month - 1];
    }
}
