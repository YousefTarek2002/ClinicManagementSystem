using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public enum NotificationType
    {
        [Display(Name = "معلومة")]
        Info = 1,
        [Display(Name = "تنبيه")]
        Warning = 2,
        [Display(Name = "تذكير")]
        Reminder = 3
    }

    // An in-system notification addressed to a single user account. Created by
    // NotificationService, either directly after an action (new appointment)
    // or from AppointmentReminderBackgroundService on a timer.
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        // Relative app URL the notification links to when clicked.
        [StringLength(300)]
        public string? Url { get; set; }

        public NotificationType Type { get; set; } = NotificationType.Info;

        public bool IsRead { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.Now;
    }
}
