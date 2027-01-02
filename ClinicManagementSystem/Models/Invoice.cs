using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagementSystem.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        [Display(Name = "رقم الفاتورة")]
        [StringLength(20)]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "المريض مطلوب")]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }
        public Patient? Patient { get; set; }

        [Display(Name = "الموعد المرتبط")]
        public int? AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Display(Name = "تاريخ الفاتورة")]
        [DataType(DataType.Date)]
        public DateTime InvoiceDate { get; set; } = DateTime.Today;

        [Display(Name = "الحالة")]
        public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;

        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        // Set once AppointmentReminderBackgroundService has notified reception
        // that this invoice is overdue, so it is only flagged once.
        public bool OverdueNotified { get; set; } = false;

        public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        [NotMapped]
        [Display(Name = "الإجمالي")]
        public decimal TotalAmount => Items?.Sum(i => i.Quantity * i.UnitPrice) ?? 0;

        [NotMapped]
        [Display(Name = "المدفوع")]
        public decimal TotalPaid => Payments?.Sum(p => p.Amount) ?? 0;

        [NotMapped]
        [Display(Name = "المتبقي")]
        public decimal Balance => TotalAmount - TotalPaid;
    }
}
