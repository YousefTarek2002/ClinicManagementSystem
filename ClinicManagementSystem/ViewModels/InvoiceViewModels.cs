using System.ComponentModel.DataAnnotations;
using ClinicManagementSystem.Models;

namespace ClinicManagementSystem.ViewModels
{
    public class InvoiceCreateViewModel
    {
        [Required(ErrorMessage = "المريض مطلوب")]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }

        [Display(Name = "الموعد المرتبط (اختياري)")]
        public int? AppointmentId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "تاريخ الفاتورة")]
        public DateTime InvoiceDate { get; set; } = DateTime.Today;

        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        public List<InvoiceItemInputModel> Items { get; set; } = new() { new InvoiceItemInputModel() };
    }

    public class InvoiceItemInputModel
    {
        [Required(ErrorMessage = "الوصف مطلوب")]
        [StringLength(200)]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = string.Empty;

        [Range(1, 1000)]
        [Display(Name = "الكمية")]
        public int Quantity { get; set; } = 1;

        [Range(0, 1000000)]
        [Display(Name = "سعر الوحدة")]
        public decimal UnitPrice { get; set; }
    }

    public class AddPaymentViewModel
    {
        public int InvoiceId { get; set; }

        [Range(0.01, 1000000, ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
        [Display(Name = "المبلغ")]
        public decimal Amount { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "تاريخ الدفع")]
        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [Display(Name = "طريقة الدفع")]
        public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

        [StringLength(100)]
        [Display(Name = "رقم المرجع")]
        public string? ReferenceNumber { get; set; }

        [StringLength(300)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }
    }

    public class DashboardViewModel
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TodayAppointmentsCount { get; set; }
        public List<Appointment> TodayAppointments { get; set; } = new();
        public decimal MonthRevenue { get; set; }
        public decimal OutstandingBalance { get; set; }
        public int UnpaidInvoicesCount { get; set; }
    }
}
