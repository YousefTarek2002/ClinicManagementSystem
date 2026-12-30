using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public class InvoiceItem
    {
        public int Id { get; set; }

        public int InvoiceId { get; set; }
        public Invoice? Invoice { get; set; }

        [Required(ErrorMessage = "الوصف مطلوب")]
        [StringLength(200)]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = string.Empty;

        [Range(1, 1000)]
        [Display(Name = "الكمية")]
        public int Quantity { get; set; } = 1;

        [Range(0, 1000000)]
        [Display(Name = "سعر الوحدة")]
        [DataType(DataType.Currency)]
        public decimal UnitPrice { get; set; }
    }
}
