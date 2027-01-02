using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    // Metadata for a file (scan, lab result, report) attached to a patient's
    // record. The physical file is stored outside wwwroot and served only
    // through an authorized controller action, never as a static file.
    public class MedicalAttachment
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "المريض")]
        public int PatientId { get; set; }
        public Patient? Patient { get; set; }

        public int? MedicalRecordId { get; set; }
        public MedicalRecord? MedicalRecord { get; set; }

        [Required]
        [StringLength(260)]
        [Display(Name = "اسم الملف")]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string StoredFileName { get; set; } = string.Empty;

        [StringLength(120)]
        public string ContentType { get; set; } = "application/octet-stream";

        public long FileSizeBytes { get; set; }

        [StringLength(250)]
        [Display(Name = "وصف")]
        public string? Description { get; set; }

        [Display(Name = "تاريخ الرفع")]
        public DateTime UploadedOn { get; set; } = DateTime.Now;

        [StringLength(150)]
        public string? UploadedByName { get; set; }
    }
}
