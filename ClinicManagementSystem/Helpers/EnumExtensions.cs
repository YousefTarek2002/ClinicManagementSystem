using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Helpers
{
    public static class EnumExtensions
    {
        // Returns the Arabic label set via [Display(Name = "...")] on an enum value,
        // falling back to the raw enum name when none is set.
        public static string GetDisplayName(this Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            if (field == null) return value.ToString();

            var attribute = field.GetCustomAttributes(typeof(DisplayAttribute), false)
                .FirstOrDefault() as DisplayAttribute;

            return attribute?.Name ?? value.ToString();
        }
    }
}
