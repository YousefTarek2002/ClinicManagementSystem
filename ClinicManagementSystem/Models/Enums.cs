using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public enum EmployeeRole
    {
        [Display(Name = "طبيب")]
        Doctor = 1,
        [Display(Name = "موظف استقبال")]
        Receptionist = 2,
        [Display(Name = "ممرض/ة")]
        Nurse = 3,
        [Display(Name = "إداري")]
        Admin = 4 // keep value stable: stored as int in the database
    }

    public enum Gender
    {
        [Display(Name = "ذكر")]
        Male = 1,
        [Display(Name = "أنثى")]
        Female = 2
    }

    public enum AppointmentStatus
    {
        [Display(Name = "مجدول")]
        Scheduled = 1,
        [Display(Name = "مؤكد")]
        Confirmed = 2,
        [Display(Name = "جارٍ")]
        InProgress = 3,
        [Display(Name = "مكتمل")]
        Completed = 4,
        [Display(Name = "ملغى")]
        Cancelled = 5,
        [Display(Name = "لم يحضر")]
        NoShow = 6
    }

    public enum InvoiceStatus
    {
        [Display(Name = "غير مدفوعة")]
        Unpaid = 1,
        [Display(Name = "مدفوعة جزئياً")]
        PartiallyPaid = 2,
        [Display(Name = "مدفوعة بالكامل")]
        Paid = 3,
        [Display(Name = "ملغاة")]
        Cancelled = 4
    }

    public enum PaymentMethod
    {
        [Display(Name = "نقداً")]
        Cash = 1,
        [Display(Name = "بطاقة")]
        Card = 2,
        [Display(Name = "تحويل بنكي")]
        BankTransfer = 3,
        [Display(Name = "تأمين")]
        Insurance = 4
    }
}
