using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public class Patient
    {
        public int Id { get; set; }

        // Human-friendly unique medical record number, auto-generated on create.
        [Display(Name = "رقم الملف الطبي")]
        [StringLength(20)]
        public string MedicalRecordNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [StringLength(150)]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "الجنس")]
        public Gender Gender { get; set; }

        [Required(ErrorMessage = "تاريخ الميلاد مطلوب")]
        [DataType(DataType.Date)]
        [Display(Name = "تاريخ الميلاد")]
        public DateTime DateOfBirth { get; set; }

        [Phone(ErrorMessage = "رقم هاتف غير صحيح")]
        [StringLength(20)]
        [Display(Name = "رقم الهاتف")]
        public string? PhoneNumber { get; set; }

        [EmailAddress(ErrorMessage = "بريد إلكتروني غير صحيح")]
        [StringLength(100)]
        [Display(Name = "البريد الإلكتروني")]
        public string? Email { get; set; }

        [StringLength(250)]
        [Display(Name = "العنوان")]
        public string? Address { get; set; }

        [StringLength(100)]
        [Display(Name = "جهة اتصال للطوارئ")]
        public string? EmergencyContactName { get; set; }

        [Phone]
        [StringLength(20)]
        [Display(Name = "هاتف الطوارئ")]
        public string? EmergencyContactPhone { get; set; }

        [StringLength(10)]
        [Display(Name = "فصيلة الدم")]
        public string? BloodType { get; set; }

        [StringLength(1000)]
        [Display(Name = "الحساسية")]
        public string? Allergies { get; set; }

        [StringLength(2000)]
        [Display(Name = "التاريخ المرضي / ملاحظات")]
        public string? MedicalHistory { get; set; }

        [Display(Name = "تاريخ التسجيل")]
        public DateTime RegisteredOn { get; set; } = DateTime.Now;

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

        [Display(Name = "العمر")]
        public int Age
        {
            get
            {
                var today = DateTime.Today;
                var age = today.Year - DateOfBirth.Year;
                if (DateOfBirth.Date > today.AddYears(-age)) age--;
                return age;
            }
        }
    }
}
