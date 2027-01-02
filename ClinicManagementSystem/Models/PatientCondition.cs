using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public enum PatientConditionType
    {
        [Display(Name = "حساسية")]
        Allergy = 1,
        [Display(Name = "مرض مزمن")]
        Chronic = 2
    }

    // A single entry in a patient's structured medical background: either a
    // known allergy or an ongoing chronic condition. Kept as one table with a
    // Type discriminator so both lists share the same simple CRUD surface.
    public class PatientCondition
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }
        public Patient? Patient { get; set; }

        [Display(Name = "النوع")]
        public PatientConditionType Type { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        [StringLength(150)]
        [Display(Name = "الاسم")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "الخطورة / ملاحظة مختصرة")]
        public string? Severity { get; set; }

        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        [Display(Name = "تاريخ التسجيل")]
        public DateTime RecordedOn { get; set; } = DateTime.Now;

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;
    }
}
