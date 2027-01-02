using ClinicManagementSystem.Data;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Receptionist,Doctor")]
    public class PatientsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _auditService;
        private readonly UserManager<ApplicationUser> _userManager;

        public PatientsController(
            ApplicationDbContext context,
            AuditService auditService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _auditService = auditService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Patients.Where(p => p.IsActive).AsQueryable();

            // A doctor can only discover patients who have an appointment
            // assigned to the employee record linked to the signed-in account.
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.EmployeeId == null)
                    return View(new List<Patient>());

                var doctorId = currentUser.EmployeeId.Value;
                query = query.Where(p => p.Appointments.Any(a => a.DoctorId == doctorId));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.FullName.Contains(search) ||
                    p.MedicalRecordNumber.Contains(search) ||
                    (p.PhoneNumber != null && p.PhoneNumber.Contains(search)));
            }

            ViewData["Search"] = search;
            var patients = await query.OrderBy(p => p.FullName).ToListAsync();
            return View(patients);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            IQueryable<Patient> query = _context.Patients
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Doctor)
                .Include(p => p.Conditions)
                .Include(p => p.MedicalRecords).ThenInclude(r => r.Doctor)
                .Include(p => p.Prescriptions).ThenInclude(pr => pr.Doctor)
                .Include(p => p.Prescriptions).ThenInclude(pr => pr.Items)
                .Include(p => p.Attachments);

            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.EmployeeId == null) return Forbid();

                var doctorId = currentUser.EmployeeId.Value;
                query = query.Where(p =>
                    p.Id == id &&
                    p.IsActive &&
                    p.Appointments.Any(a => a.DoctorId == doctorId));

                var doctorPatient = await query.FirstOrDefaultAsync();
                if (doctorPatient == null) return NotFound();

                // Do not load other doctors' appointments or financial records
                // into a doctor's patient details page. Conditions (allergies /
                // chronic diseases) stay visible to every treating doctor for safety.
                doctorPatient.Appointments = doctorPatient.Appointments
                    .Where(a => a.DoctorId == doctorId)
                    .ToList();
                doctorPatient.MedicalRecords = doctorPatient.MedicalRecords
                    .Where(r => r.DoctorId == doctorId)
                    .ToList();
                doctorPatient.Prescriptions = doctorPatient.Prescriptions
                    .Where(pr => pr.DoctorId == doctorId)
                    .ToList();

                return View(doctorPatient);
            }

            query = query
                .Include(p => p.Invoices).ThenInclude(i => i.Items)
                .Include(p => p.Invoices).ThenInclude(i => i.Payments);

            var patient = await query.FirstOrDefaultAsync(p => p.Id == id);
            if (patient == null) return NotFound();
            return View(patient);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        public IActionResult Create() => View(new Patient());

        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Patient patient)
        {
            if (!ModelState.IsValid) return View(patient);

            patient.MedicalRecordNumber = await GenerateMrnAsync();
            patient.RegisteredOn = DateTime.Now;
            patient.IsActive = true;

            _context.Add(patient);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "Patient", patient.Id.ToString(),
                $"تسجيل مريض جديد: {patient.FullName} ({patient.MedicalRecordNumber})");

            TempData["Success"] = "تم تسجيل المريض بنجاح برقم ملف " + patient.MedicalRecordNumber;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var patient = await _context.Patients.FindAsync(id);
            if (patient == null) return NotFound();
            return View(patient);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Patient patient)
        {
            if (id != patient.Id) return NotFound();
            if (!ModelState.IsValid) return View(patient);

            var existing = await _context.Patients.FindAsync(id);
            if (existing == null) return NotFound();

            existing.FullName = patient.FullName;
            existing.Gender = patient.Gender;
            existing.DateOfBirth = patient.DateOfBirth;
            existing.PhoneNumber = patient.PhoneNumber;
            existing.Email = patient.Email;
            existing.Address = patient.Address;
            existing.EmergencyContactName = patient.EmergencyContactName;
            existing.EmergencyContactPhone = patient.EmergencyContactPhone;
            existing.BloodType = patient.BloodType;
            existing.Allergies = patient.Allergies;
            existing.MedicalHistory = patient.MedicalHistory;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Update", "Patient", existing.Id.ToString(),
                $"تحديث بيانات المريض: {existing.FullName} ({existing.MedicalRecordNumber})");

            TempData["Success"] = "تم تحديث بيانات المريض";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Id == id);
            if (patient == null) return NotFound();
            return View(patient);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var patient = await _context.Patients.FindAsync(id);
            if (patient != null)
            {
                // Soft delete: keep medical history and invoices for audit purposes.
                patient.IsActive = false;
                await _context.SaveChangesAsync();

                await _auditService.LogAsync("Archive", "Patient", patient.Id.ToString(),
                    $"أرشفة ملف المريض: {patient.FullName} ({patient.MedicalRecordNumber})");

                TempData["Success"] = "تم أرشفة ملف المريض";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> GenerateMrnAsync()
        {
            var year = DateTime.Now.Year;
            var countThisYear = await _context.Patients
                .CountAsync(p => p.MedicalRecordNumber.StartsWith($"P{year}"));
            return $"P{year}-{(countThisYear + 1):D4}";
        }
    }
}
