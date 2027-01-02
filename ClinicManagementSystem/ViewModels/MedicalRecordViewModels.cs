using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.ViewModels
{
    public class PrescriptionCreateViewModel
    {
        public int PatientId { get; set; }

        [Required(ErrorMessage = "يجب اختيار الطبيب")]
        [Display(Name = "الطبيب")]
        public int DoctorId { get; set; }

        public int? AppointmentId { get; set; }

        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        [Display(Name = "الأدوية")]
        public List<PrescriptionItemInputModel> Items { get; set; } = new() { new PrescriptionItemInputModel() };
    }

    public class PrescriptionItemInputModel
    {
        [Required(ErrorMessage = "اسم الدواء مطلوب")]
        [StringLength(150)]
        [Display(Name = "الدواء")]
        public string MedicationName { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "الجرعة")]
        public string? Dosage { get; set; }

        [StringLength(80)]
        [Display(Name = "التكرار")]
        public string? Frequency { get; set; }

        [Range(1, 365)]
        [Display(Name = "المدة (أيام)")]
        public int? DurationDays { get; set; }

        [StringLength(250)]
        [Display(Name = "تعليمات")]
        public string? Instructions { get; set; }
    }
}
