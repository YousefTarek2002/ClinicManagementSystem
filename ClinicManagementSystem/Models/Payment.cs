using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public class Payment
    {
        public int Id { get; set; }

        [Required]
        public int InvoiceId { get; set; }
        public Invoice? Invoice { get; set; }

        [Range(0.01, 1000000, ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
        [Display(Name = "المبلغ")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [Display(Name = "تاريخ الدفع")]
        [DataType(DataType.Date)]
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
}
