using ClinicManagementSystem.Data;
using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AuditService _auditService;
        private readonly NotificationService _notificationService;

        public AppointmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            AuditService auditService,
            NotificationService notificationService)
        {
            _context = context;
            _userManager = userManager;
            _auditService = auditService;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(DateTime? date, int? doctorId)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .AsQueryable();

            // Doctors only ever see their own schedule.
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var currentEmployeeId = await GetCurrentDoctorIdAsync();
                if (currentEmployeeId == null) return View(new List<Appointment>());
                query = query.Where(a => a.DoctorId == currentEmployeeId.Value);
            }
            else if (doctorId.HasValue)
            {
                query = query.Where(a => a.DoctorId == doctorId.Value);
            }

            var day = (date ?? DateTime.Today).Date;
            var nextDay = day.AddDays(1);
            query = query.Where(a =>
                a.AppointmentDateTime >= day &&
                a.AppointmentDateTime < nextDay);

            ViewData["SelectedDate"] = day;
            ViewData["DoctorId"] = doctorId;
            ViewData["Doctors"] = await _context.Employees
                .Where(e => e.Role == EmployeeRole.Doctor && e.IsActive)
                .OrderBy(e => e.FullName)
                .ToListAsync();

            var appointments = await query.OrderBy(a => a.AppointmentDateTime).ToListAsync();
            return View(appointments);
        }

        // Full-calendar month/week/day view. Reuses the same role-based
        // visibility rules as Index, but renders every matching appointment
        // instead of a single day.
        public async Task<IActionResult> Calendar(int? doctorId)
        {
            ViewData["DoctorId"] = doctorId;
            ViewData["Doctors"] = await _context.Employees
                .Where(e => e.Role == EmployeeRole.Doctor && e.IsActive)
                .OrderBy(e => e.FullName)
                .ToListAsync();

            return View();
        }

        // JSON feed consumed by FullCalendar on the Calendar view above.
        [HttpGet]
        public async Task<IActionResult> CalendarEvents(DateTime start, DateTime end, int? doctorId)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Where(a => a.AppointmentDateTime >= start && a.AppointmentDateTime < end)
                .AsQueryable();

            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var currentEmployeeId = await GetCurrentDoctorIdAsync();
                if (currentEmployeeId == null) return Json(Array.Empty<object>());
                query = query.Where(a => a.DoctorId == currentEmployeeId.Value);
            }
            else if (doctorId.HasValue)
            {
                query = query.Where(a => a.DoctorId == doctorId.Value);
            }

            var appointments = await query.ToListAsync();

            var events = appointments.Select(a => new
            {
                id = a.Id,
                title = $"{a.Patient?.FullName} - {a.Doctor?.FullName}",
                start = a.AppointmentDateTime.ToString("s"),
                end = a.AppointmentEnd.ToString("s"),
                url = Url.Action(nameof(Details), new { id = a.Id }),
                color = StatusColor(a.Status)
            });

            return Json(events);
        }

        private static string StatusColor(AppointmentStatus status) => status switch
        {
            AppointmentStatus.Scheduled => "#6c757d",
            AppointmentStatus.Confirmed => "#0d6efd",
            AppointmentStatus.InProgress => "#fd7e14",
            AppointmentStatus.Completed => "#198754",
            AppointmentStatus.Cancelled => "#dc3545",
            AppointmentStatus.NoShow => "#343a40",
            _ => "#6c757d"
        };

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Invoice)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (appointment == null) return NotFound();

            if (!await CanAccessAppointment(appointment)) return Forbid();
            return View(appointment);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            return View(new Appointment());
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment appointment)
        {
            ModelState.Remove(nameof(Appointment.Patient));
            ModelState.Remove(nameof(Appointment.Doctor));

            await ValidateAppointmentReferencesAsync(appointment);

            await ValidateAppointmentReferencesAsync(appointment);

            if (await HasConflictAsync(appointment))
            {
                ModelState.AddModelError(string.Empty, "يوجد تعارض مع موعد آخر لنفس الطبيب في هذا التوقيت");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(appointment);
            }

            appointment.Status = AppointmentStatus.Scheduled;
            appointment.CreatedOn = DateTime.Now;

            _context.Add(appointment);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "Appointment", appointment.Id.ToString(),
                $"حجز موعد للمريض #{appointment.PatientId} مع الطبيب #{appointment.DoctorId} في {appointment.AppointmentDateTime:yyyy/MM/dd hh:mm tt}");

            var doctorUser = await _userManager.Users
                .FirstOrDefaultAsync(u => u.EmployeeId == appointment.DoctorId && u.IsActive);
            if (doctorUser != null)
            {
                var patientName = (await _context.Patients.FindAsync(appointment.PatientId))?.FullName;
                await _notificationService.NotifyUserAsync(
                    doctorUser.Id,
                    "موعد جديد",
                    $"تم حجز موعد جديد لك مع {patientName} في {appointment.AppointmentDateTime:yyyy/MM/dd hh:mm tt}",
                    Url.Action(nameof(Details), new { id = appointment.Id }),
                    NotificationType.Info);
            }

            TempData["Success"] = "تم حجز الموعد بنجاح";
            return RedirectToAction(nameof(Index), new { date = appointment.AppointmentDateTime.Date });
        }

        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();
            await PopulateDropdowns();
            return View(appointment);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Appointment appointment)
        {
            if (id != appointment.Id) return NotFound();
            ModelState.Remove(nameof(Appointment.Patient));
            ModelState.Remove(nameof(Appointment.Doctor));

            if (await HasConflictAsync(appointment))
            {
                ModelState.AddModelError(string.Empty, "يوجد تعارض مع موعد آخر لنفس الطبيب في هذا التوقيت");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(appointment);
            }

            var existing = await _context.Appointments.FindAsync(id);
            if (existing == null) return NotFound();

            existing.PatientId = appointment.PatientId;
            existing.DoctorId = appointment.DoctorId;
            existing.AppointmentDateTime = appointment.AppointmentDateTime;
            existing.DurationMinutes = appointment.DurationMinutes;
            existing.Reason = appointment.Reason;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Update", "Appointment", existing.Id.ToString(),
                $"تعديل الموعد #{existing.Id} إلى {existing.AppointmentDateTime:yyyy/MM/dd hh:mm tt}");

            TempData["Success"] = "تم تحديث الموعد";
            return RedirectToAction(nameof(Index), new { date = existing.AppointmentDateTime.Date });
        }

        // Doctors update status/notes on their own appointments; reception can also cancel/no-show.
        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist,Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? doctorNotes)
        {
            if (!Enum.IsDefined(typeof(AppointmentStatus), status))
                return BadRequest();

            if (doctorNotes?.Length > 2000)
            {
                ModelState.AddModelError(nameof(doctorNotes), "ملاحظات الطبيب يجب ألا تتجاوز 2000 حرف");
                return BadRequest(ModelState);
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();
            if (!await CanAccessAppointment(appointment)) return Forbid();

            // Doctors may update the clinical progress of their own appointments,
            // while cancellation and no-show actions remain with administration/reception.
            if (User.IsInRole("Doctor") &&
                !User.IsInRole("Admin") &&
                !User.IsInRole("Receptionist") &&
                status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
            {
                return Forbid();
            }

            appointment.Status = status;
            if (!string.IsNullOrWhiteSpace(doctorNotes)) appointment.DoctorNotes = doctorNotes;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("StatusChange", "Appointment", appointment.Id.ToString(),
                $"تغيير حالة الموعد #{appointment.Id} إلى {status.GetDisplayName()}");

            TempData["Success"] = "تم تحديث حالة الموعد";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (appointment == null) return NotFound();
            return View(appointment);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                await _context.SaveChangesAsync();

                await _auditService.LogAsync("Cancel", "Appointment", appointment.Id.ToString(), $"إلغاء الموعد #{appointment.Id}");

                TempData["Success"] = "تم إلغاء الموعد";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateAppointmentReferencesAsync(Appointment appointment)
        {
            var patientIsActive = await _context.Patients
                .AnyAsync(p => p.Id == appointment.PatientId && p.IsActive);

            if (!patientIsActive)
                ModelState.AddModelError(nameof(Appointment.PatientId), "المريض غير موجود أو ملفه غير نشط");

            var doctorIsActive = await _context.Employees
                .AnyAsync(e => e.Id == appointment.DoctorId &&
                               e.Role == EmployeeRole.Doctor &&
                               e.IsActive);

            if (!doctorIsActive)
                ModelState.AddModelError(nameof(Appointment.DoctorId), "الطبيب غير موجود أو غير نشط");
        }

        private async Task<bool> HasConflictAsync(Appointment appointment)
        {
            var start = appointment.AppointmentDateTime;
            var end = start.AddMinutes(appointment.DurationMinutes <= 0 ? 30 : appointment.DurationMinutes);

            return await _context.Appointments
                .Where(a => a.Id != appointment.Id
                    && a.DoctorId == appointment.DoctorId
                    && a.Status != AppointmentStatus.Cancelled
                    && a.Status != AppointmentStatus.NoShow
                    && a.AppointmentDateTime < end
                    && a.AppointmentDateTime.AddMinutes(a.DurationMinutes) > start)
                .AnyAsync();
        }

        private async Task<bool> CanAccessAppointment(Appointment appointment)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Receptionist")) return true;

            if (User.IsInRole("Doctor"))
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                return doctorId.HasValue && doctorId.Value == appointment.DoctorId;
            }

            return false;
        }

        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user?.EmployeeId;
        }

        private async Task PopulateDropdowns()
        {
            ViewBag.Patients = await _context.Patients
                .Where(p => p.IsActive)
                .OrderBy(p => p.FullName)
                .ToListAsync();

            ViewBag.Doctors = await _context.Employees
                .Where(e => e.Role == EmployeeRole.Doctor && e.IsActive)
                .OrderBy(e => e.FullName)
                .ToListAsync();
        }
    }
}
