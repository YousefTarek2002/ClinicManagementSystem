using ClinicManagementSystem.Data;
using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    // All actions here hang off a patient's record (Patients/Details links into
    // them) rather than having an Index of their own.
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class MedicalRecordsController : Controller
    {
        private const long MaxAttachmentBytes = 10 * 1024 * 1024; // 10 MB
        private static readonly string[] AllowedExtensions = { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AuditService _auditService;
        private readonly IWebHostEnvironment _environment;

        public MedicalRecordsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            AuditService auditService,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _auditService = auditService;
            _environment = environment;
        }

        // ---------- Conditions (allergies / chronic diseases) ----------

        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> CreateCondition(int patientId, PatientConditionType type)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound();

            ViewBag.PatientName = patient.FullName;
            return View(new PatientCondition { PatientId = patientId, Type = type });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCondition(PatientCondition model)
        {
            ModelState.Remove(nameof(PatientCondition.Patient));

            var patient = await _context.Patients.FindAsync(model.PatientId);
            if (patient == null) ModelState.AddModelError(nameof(model.PatientId), "المريض غير موجود");

            if (!ModelState.IsValid)
            {
                ViewBag.PatientName = patient?.FullName;
                return View(model);
            }

            model.RecordedOn = DateTime.Now;
            model.IsActive = true;

            _context.Add(model);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "PatientCondition", model.Id.ToString(),
                $"إضافة {model.Type.GetDisplayName()} للمريض #{model.PatientId}: {model.Name}");

            TempData["Success"] = "تمت الإضافة بنجاح";
            return RedirectToAction("Details", "Patients", new { id = model.PatientId });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCondition(int id)
        {
            var condition = await _context.PatientConditions.FindAsync(id);
            if (condition == null) return NotFound();

            var patientId = condition.PatientId;
            _context.Remove(condition);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Delete", "PatientCondition", id.ToString(), $"حذف {condition.Name}");

            TempData["Success"] = "تم الحذف";
            return RedirectToAction("Details", "Patients", new { id = patientId });
        }

        // ---------- Visit notes (diagnosis) ----------

        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> CreateVisit(int patientId, int? appointmentId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound();

            ViewBag.PatientName = patient.FullName;
            await PopulateDoctors();

            return View(new MedicalRecord
            {
                PatientId = patientId,
                AppointmentId = appointmentId,
                DoctorId = await GetDefaultDoctorIdAsync()
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVisit(MedicalRecord model)
        {
            ModelState.Remove(nameof(MedicalRecord.Patient));
            ModelState.Remove(nameof(MedicalRecord.Doctor));
            ModelState.Remove(nameof(MedicalRecord.Appointment));

            var patient = await _context.Patients.FindAsync(model.PatientId);
            if (patient == null) ModelState.AddModelError(nameof(model.PatientId), "المريض غير موجود");

            if (!await _context.Employees.AnyAsync(e => e.Id == model.DoctorId && e.Role == EmployeeRole.Doctor))
                ModelState.AddModelError(nameof(model.DoctorId), "الطبيب غير موجود");

            if (!ModelState.IsValid)
            {
                ViewBag.PatientName = patient?.FullName;
                await PopulateDoctors();
                return View(model);
            }

            model.CreatedOn = DateTime.Now;
            model.CreatedByName = User.Identity?.Name;

            _context.Add(model);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "MedicalRecord", model.Id.ToString(),
                $"تسجيل زيارة للمريض #{model.PatientId}: {model.Diagnosis}");

            TempData["Success"] = "تم حفظ السجل الطبي";
            return RedirectToAction("Details", "Patients", new { id = model.PatientId });
        }

        // ---------- Prescriptions ----------

        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> CreatePrescription(int patientId, int? appointmentId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound();

            ViewBag.PatientName = patient.FullName;
            await PopulateDoctors();

            return View(new PrescriptionCreateViewModel
            {
                PatientId = patientId,
                AppointmentId = appointmentId,
                DoctorId = await GetDefaultDoctorIdAsync()
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePrescription(PrescriptionCreateViewModel model)
        {
            model.Items = model.Items?.Where(i => !string.IsNullOrWhiteSpace(i.MedicationName)).ToList()
                ?? new List<PrescriptionItemInputModel>();

            if (model.Items.Count == 0)
                ModelState.AddModelError(string.Empty, "يجب إضافة دواء واحد على الأقل");

            var patient = await _context.Patients.FindAsync(model.PatientId);
            if (patient == null) ModelState.AddModelError(nameof(model.PatientId), "المريض غير موجود");

            if (!await _context.Employees.AnyAsync(e => e.Id == model.DoctorId && e.Role == EmployeeRole.Doctor))
                ModelState.AddModelError(nameof(model.DoctorId), "الطبيب غير موجود");

            if (!ModelState.IsValid)
            {
                ViewBag.PatientName = patient?.FullName;
                await PopulateDoctors();
                return View(model);
            }

            var prescription = new Prescription
            {
                PatientId = model.PatientId,
                DoctorId = model.DoctorId,
                AppointmentId = model.AppointmentId,
                IssuedOn = DateTime.Now,
                Notes = model.Notes,
                Items = model.Items.Select(i => new PrescriptionItem
                {
                    MedicationName = i.MedicationName,
                    Dosage = i.Dosage,
                    Frequency = i.Frequency,
                    DurationDays = i.DurationDays,
                    Instructions = i.Instructions
                }).ToList()
            };

            _context.Add(prescription);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "Prescription", prescription.Id.ToString(),
                $"إصدار وصفة طبية للمريض #{prescription.PatientId} ({prescription.Items.Count} دواء)");

            TempData["Success"] = "تم حفظ الوصفة الطبية";
            return RedirectToAction("Details", "Patients", new { id = prescription.PatientId });
        }

        // ---------- Attachments ----------

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxAttachmentBytes)]
        public async Task<IActionResult> UploadAttachment(int patientId, IFormFile file, string? description, int? medicalRecordId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound();

            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "اختر ملفاً للرفع";
                return RedirectToAction("Details", "Patients", new { id = patientId });
            }

            if (file.Length > MaxAttachmentBytes)
            {
                TempData["Error"] = "حجم الملف أكبر من 10 ميجابايت";
                return RedirectToAction("Details", "Patients", new { id = patientId });
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                TempData["Error"] = "نوع الملف غير مسموح (PDF أو صورة فقط)";
                return RedirectToAction("Details", "Patients", new { id = patientId });
            }

            var storageRoot = Path.Combine(_environment.ContentRootPath, "MedicalAttachments", patientId.ToString());
            Directory.CreateDirectory(storageRoot);

            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(storageRoot, storedFileName);

            await using (var stream = System.IO.File.Create(fullPath))
            {
                await file.CopyToAsync(stream);
            }

            var attachment = new MedicalAttachment
            {
                PatientId = patientId,
                MedicalRecordId = medicalRecordId,
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                FileSizeBytes = file.Length,
                Description = description,
                UploadedOn = DateTime.Now,
                UploadedByName = User.Identity?.Name
            };

            _context.Add(attachment);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Upload", "MedicalAttachment", attachment.Id.ToString(),
                $"رفع مرفق {attachment.FileName} للمريض #{patientId}");

            TempData["Success"] = "تم رفع المرفق";
            return RedirectToAction("Details", "Patients", new { id = patientId });
        }

        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var attachment = await _context.MedicalAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            var fullPath = Path.Combine(_environment.ContentRootPath, "MedicalAttachments",
                attachment.PatientId.ToString(), attachment.StoredFileName);

            if (!System.IO.File.Exists(fullPath)) return NotFound();

            var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);
            return File(bytes, attachment.ContentType, attachment.FileName);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _context.MedicalAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            var patientId = attachment.PatientId;
            var fullPath = Path.Combine(_environment.ContentRootPath, "MedicalAttachments",
                attachment.PatientId.ToString(), attachment.StoredFileName);

            _context.Remove(attachment);
            await _context.SaveChangesAsync();

            if (System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); }
                catch { /* best-effort cleanup; the DB record is already gone */ }
            }

            await _auditService.LogAsync("Delete", "MedicalAttachment", id.ToString(), $"حذف مرفق {attachment.FileName}");

            TempData["Success"] = "تم حذف المرفق";
            return RedirectToAction("Details", "Patients", new { id = patientId });
        }

        private async Task PopulateDoctors()
        {
            ViewBag.Doctors = await _context.Employees
                .Where(e => e.Role == EmployeeRole.Doctor && e.IsActive)
                .OrderBy(e => e.FullName)
                .ToListAsync();
        }

        private async Task<int> GetDefaultDoctorIdAsync()
        {
            if (User.IsInRole("Doctor"))
            {
                var user = await _userManager.GetUserAsync(User);
                if (user?.EmployeeId != null) return user.EmployeeId.Value;
            }
            return 0;
        }
    }
}
