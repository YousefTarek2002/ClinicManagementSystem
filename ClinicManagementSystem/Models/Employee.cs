using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    // Covers doctors, receptionists, nurses and admin staff in one table,
    // distinguished by Role. Doctor-only fields are nullable for other roles.
    public class Employee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [StringLength(150)]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "الوظيفة")]
        public EmployeeRole Role { get; set; }

        // Doctor-specific
        [StringLength(100)]
        [Display(Name = "التخصص")]
        public string? Specialization { get; set; }

        [StringLength(50)]
        [Display(Name = "رقم الترخيص الطبي")]
        public string? LicenseNumber { get; set; }

        [Display(Name = "سعر الكشف")]
        [Range(0, 1000000)]
        public decimal? ConsultationFee { get; set; }

        [Phone(ErrorMessage = "رقم هاتف غير صحيح")]
        [StringLength(20)]
        [Display(Name = "رقم الهاتف")]
        public string? PhoneNumber { get; set; }

        [EmailAddress(ErrorMessage = "بريد إلكتروني غير صحيح")]
        [StringLength(100)]
        [Display(Name = "البريد الإلكتروني")]
        public string? Email { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "تاريخ التعيين")]
        public DateTime HireDate { get; set; } = DateTime.Today;

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

        [Display(Name = "لديه حساب دخول")]
        public bool HasUserAccount { get; set; }
    }
}
