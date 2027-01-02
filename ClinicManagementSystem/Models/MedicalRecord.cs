using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    // A clinical note written by a doctor for a single visit: diagnosis plus
    // free-form notes, optionally tied to the appointment it was written during.
    public class MedicalRecord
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

        [Display(Name = "تاريخ الزيارة")]
        public DateTime VisitDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "التشخيص مطلوب")]
        [StringLength(300)]
        [Display(Name = "التشخيص")]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(3000)]
        [Display(Name = "ملاحظات الزيارة")]
        public string? Notes { get; set; }

        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedOn { get; set; } = DateTime.Now;

        [StringLength(150)]
        public string? CreatedByName { get; set; }

        public ICollection<MedicalAttachment> Attachments { get; set; } = new List<MedicalAttachment>();
    }
}
