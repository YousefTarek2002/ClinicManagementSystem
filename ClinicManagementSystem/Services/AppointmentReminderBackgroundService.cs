using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Services
{
    // Runs for the lifetime of the app (registered as a hosted service).
    // Each tick opens its own DI scope, because the scoped DbContext /
    // UserManager / NotificationService can't be injected directly into a
    // singleton background service.
    public class AppointmentReminderBackgroundService : BackgroundService
    {
        private const int TickMinutes = 5;
        private static readonly TimeSpan ReminderWindow = TimeSpan.FromMinutes(60);
        private static readonly TimeSpan OverdueAfter = TimeSpan.FromDays(7);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AppointmentReminderBackgroundService> _logger;

        public AppointmentReminderBackgroundService(IServiceScopeFactory scopeFactory,
            ILogger<AppointmentReminderBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(TickMinutes));

            do
            {
                try
                {
                    await SendAppointmentRemindersAsync(stoppingToken);
                    await FlagOverdueInvoicesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "AppointmentReminderBackgroundService tick failed");
                }
            }
            while (!stoppingToken.IsCancellationRequested &&
                   await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task SendAppointmentRemindersAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

            var now = DateTime.Now;
            var windowEnd = now.Add(ReminderWindow);

            var dueAppointments = await context.Appointments
                .Include(a => a.Patient)
                .Where(a => !a.ReminderSent
                            && a.AppointmentDateTime > now
                            && a.AppointmentDateTime <= windowEnd
                            && a.Status != AppointmentStatus.Cancelled
                            && a.Status != AppointmentStatus.NoShow
                            && a.Status != AppointmentStatus.Completed)
                .ToListAsync(ct);

            foreach (var appointment in dueAppointments)
            {
                var doctorUser = await userManager.Users
                    .FirstOrDefaultAsync(u => u.EmployeeId == appointment.DoctorId && u.IsActive, ct);

                if (doctorUser != null)
                {
                    await notificationService.NotifyUserAsync(
                        doctorUser.Id,
                        "تذكير بموعد",
                        $"لديك موعد مع {appointment.Patient?.FullName} الساعة {appointment.AppointmentDateTime:HH:mm}",
                        $"/Appointments/Details/{appointment.Id}",
                        NotificationType.Reminder);
                }

                appointment.ReminderSent = true;
            }

            if (dueAppointments.Count > 0)
                await context.SaveChangesAsync(ct);
        }

        private async Task FlagOverdueInvoicesAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

            var cutoff = DateTime.Today.Subtract(OverdueAfter);

            var overdueInvoices = await context.Invoices
                .Include(i => i.Patient)
                .Where(i => !i.OverdueNotified
                            && i.InvoiceDate <= cutoff
                            && i.Status != InvoiceStatus.Paid
                            && i.Status != InvoiceStatus.Cancelled)
                .ToListAsync(ct);

            foreach (var invoice in overdueInvoices)
            {
                var message = $"الفاتورة #{invoice.Id} للمريض {invoice.Patient?.FullName} متأخرة عن السداد أكثر من أسبوع";

                await notificationService.NotifyRoleAsync(userManager, "Admin", "فاتورة متأخرة", message,
                    $"/Invoices/Details/{invoice.Id}", NotificationType.Warning);
                await notificationService.NotifyRoleAsync(userManager, "Receptionist", "فاتورة متأخرة", message,
                    $"/Invoices/Details/{invoice.Id}", NotificationType.Warning);

                invoice.OverdueNotified = true;
            }

            if (overdueInvoices.Count > 0)
                await context.SaveChangesAsync(ct);
        }
    }
}
