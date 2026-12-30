using Microsoft.AspNetCore.Identity;

namespace ClinicManagementSystem.Models
{
    // Extends the built-in Identity user so a login account can optionally
    // be linked to an Employee record (Doctor / Receptionist / Admin staff).
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public bool IsActive { get; set; } = true;

        // New accounts must change their temporary password before using the system.
        // Existing accounts remain false when the database column is added.
        public bool MustChangePassword { get; set; } = false;
    }
}
