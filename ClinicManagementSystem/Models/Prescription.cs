using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public class Prescription
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }
        public Patient? Patient { get; set; }

        [Required(ErrorMessage = "الطبيب مطلوب")]
        [Display(Name = "الطبيب")]
        public int DoctorId { get; set; }
        public Employee? Doctor { get; set; }

        [Display(Name = "الموعد المرتبط")]
        public int? AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Display(Name = "تاريخ الوصفة")]
        public DateTime IssuedOn { get; set; } = DateTime.Now;

        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
    }

    public class PrescriptionItem
    {
        public int Id { get; set; }

        public int PrescriptionId { get; set; }
        public Prescription? Prescription { get; set; }

        [Required(ErrorMessage = "اسم الدواء مطلوب")]
        [StringLength(150)]
        [Display(Name = "الدواء")]
        public string MedicationName { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "الجرعة")]
        public string? Dosage { get; set; }

        [StringLength(80)]
        [Display(Name = "عدد مرات الاستخدام")]
        public string? Frequency { get; set; }

        [Display(Name = "المدة (أيام)")]
        public int? DurationDays { get; set; }

        [StringLength(250)]
        [Display(Name = "تعليمات")]
        public string? Instructions { get; set; }
    }
}
