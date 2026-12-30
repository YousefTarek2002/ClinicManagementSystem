using ClinicManagementSystem.Data;
using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using ClinicManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class InvoicesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly InvoicePdfService _pdfService;
        private readonly AuditService _auditService;

        public InvoicesController(ApplicationDbContext context, InvoicePdfService pdfService, AuditService auditService)
        {
            _context = context;
            _pdfService = pdfService;
            _auditService = auditService;
        }

        public async Task<IActionResult> Index(InvoiceStatus? status)
        {
            var query = _context.Invoices
                .Include(i => i.Patient)
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .AsQueryable();

            if (status.HasValue) query = query.Where(i => i.Status == status.Value);

            ViewData["StatusFilter"] = status;
            var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
            return View(invoices);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var invoice = await _context.Invoices
                .Include(i => i.Patient)
                .Include(i => i.Appointment).ThenInclude(a => a!.Doctor)
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (invoice == null) return NotFound();
            return View(invoice);
        }

        public async Task<IActionResult> Pdf(int? id)
        {
            if (id == null) return NotFound();
            var invoice = await _context.Invoices
                .Include(i => i.Patient)
                .Include(i => i.Appointment).ThenInclude(a => a!.Doctor)
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (invoice == null) return NotFound();

            var pdfBytes = _pdfService.GeneratePdf(invoice);
            return File(pdfBytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
        }

        public async Task<IActionResult> Create(int? patientId, int? appointmentId)
        {
            var model = new InvoiceCreateViewModel
            {
                PatientId = patientId ?? 0,
                AppointmentId = appointmentId
            };

            if (appointmentId.HasValue)
            {
                var appt = await _context.Appointments.Include(a => a.Doctor)
                    .FirstOrDefaultAsync(a => a.Id == appointmentId.Value);
                if (appt?.Doctor?.ConsultationFee is decimal fee)
                {
                    model.Items = new List<InvoiceItemInputModel>
                    {
                        new() { Description = $"كشف - {appt.Doctor.FullName}", Quantity = 1, UnitPrice = fee }
                    };
                }
            }

            await PopulatePatients();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InvoiceCreateViewModel model)
        {
            model.Items = model.Items?.Where(i => !string.IsNullOrWhiteSpace(i.Description)).ToList()
                ?? new List<InvoiceItemInputModel>();

            if (model.Items.Count == 0)
                ModelState.AddModelError(string.Empty, "يجب إضافة بند واحد على الأقل للفاتورة");

            if (!ModelState.IsValid)
            {
                await PopulatePatients();
                return View(model);
            }

            var invoice = new Invoice
            {
                PatientId = model.PatientId,
                AppointmentId = model.AppointmentId,
                InvoiceDate = model.InvoiceDate,
                Notes = model.Notes,
                Status = InvoiceStatus.Unpaid,
                Items = model.Items.Select(i => new InvoiceItem
                {
                    Description = i.Description,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            };

            invoice.InvoiceNumber = await GenerateInvoiceNumberAsync();

            _context.Add(invoice);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Create", "Invoice", invoice.Id.ToString(),
                $"إنشاء فاتورة رقم {invoice.InvoiceNumber} للمريض #{invoice.PatientId} بإجمالي {invoice.TotalAmount:N2}");

            TempData["Success"] = "تم إنشاء الفاتورة رقم " + invoice.InvoiceNumber;
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        public async Task<IActionResult> AddPayment(int? id)
        {
            if (id == null) return NotFound();
            var invoice = await _context.Invoices
                .Include(i => i.Items).Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (invoice == null) return NotFound();
            if (invoice.Status == InvoiceStatus.Paid || invoice.Status == InvoiceStatus.Cancelled)
            {
                TempData["Error"] = "لا يمكن إضافة دفعة لفاتورة مدفوعة بالكامل أو ملغاة";
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.Invoice = invoice;
            return View(new AddPaymentViewModel { InvoiceId = id.Value, Amount = invoice.Balance });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(AddPaymentViewModel model)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Items).Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == model.InvoiceId);
            if (invoice == null) return NotFound();

            if (model.Amount > invoice.Balance)
            {
                ModelState.AddModelError(nameof(model.Amount), "المبلغ أكبر من المتبقي على الفاتورة");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Invoice = invoice;
                return View(model);
            }

            invoice.Payments.Add(new Payment
            {
                Amount = model.Amount,
                PaymentDate = model.PaymentDate,
                Method = model.Method,
                ReferenceNumber = model.ReferenceNumber,
                Notes = model.Notes
            });

            await _context.SaveChangesAsync();

            // Recompute status from the authoritative totals.
            var paid = invoice.Payments.Sum(p => p.Amount);
            invoice.Status = paid <= 0
                ? InvoiceStatus.Unpaid
                : paid >= invoice.TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Payment", "Invoice", invoice.Id.ToString(),
                $"دفعة بمبلغ {model.Amount:N2} على الفاتورة {invoice.InvoiceNumber} ({model.Method.GetDisplayName()})");

            TempData["Success"] = "تم تسجيل الدفعة بنجاح";
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice == null) return NotFound();

            invoice.Status = InvoiceStatus.Cancelled;
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("Cancel", "Invoice", invoice.Id.ToString(), $"إلغاء الفاتورة {invoice.InvoiceNumber}");

            TempData["Success"] = "تم إلغاء الفاتورة";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> GenerateInvoiceNumberAsync()
        {
            var year = DateTime.Now.Year;
            var countThisYear = await _context.Invoices
                .CountAsync(i => i.InvoiceNumber.StartsWith($"INV-{year}"));
            return $"INV-{year}-{(countThisYear + 1):D5}";
        }

        private async Task PopulatePatients()
        {
            ViewBag.Patients = await _context.Patients
                .Where(p => p.IsActive)
                .OrderBy(p => p.FullName)
                .ToListAsync();
        }
    }
}
