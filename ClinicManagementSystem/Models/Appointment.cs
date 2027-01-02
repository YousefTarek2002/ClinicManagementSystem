using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagementSystem.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "المريض مطلوب")]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }
        public Patient? Patient { get; set; }

        [Required(ErrorMessage = "الطبيب مطلوب")]
        [Display(Name = "الطبيب")]
        public int DoctorId { get; set; }
        public Employee? Doctor { get; set; }

        [Required(ErrorMessage = "تاريخ ووقت الموعد مطلوب")]
        [Display(Name = "تاريخ ووقت الموعد")]
        [DataType(DataType.DateTime)]
        public DateTime AppointmentDateTime { get; set; } = DateTime.Now.AddHours(1);

        [Range(5, 240)]
        [Display(Name = "المدة (بالدقائق)")]
        public int DurationMinutes { get; set; } = 30;

        [Display(Name = "الحالة")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

        [StringLength(100)]
        [Display(Name = "سبب الزيارة")]
        public string? Reason { get; set; }

        [StringLength(2000)]
        [Display(Name = "ملاحظات الطبيب")]
        public string? DoctorNotes { get; set; }

        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedOn { get; set; } = DateTime.Now;

        // Set once AppointmentReminderBackgroundService has sent the "قرب الموعد"
        // reminder, so it is never sent twice for the same appointment.
        public bool ReminderSent { get; set; } = false;

        [NotMapped]
        public DateTime AppointmentEnd => AppointmentDateTime.AddMinutes(DurationMinutes);

        public Invoice? Invoice { get; set; }
    }
}
