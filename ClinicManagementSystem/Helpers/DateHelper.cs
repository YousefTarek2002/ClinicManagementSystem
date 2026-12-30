namespace ClinicManagementSystem.Helpers
{
    // Gregorian dates with Arabic day/month names, built by hand so the app
    // doesn't depend on the server having Arabic culture data installed.
    public static class DateHelper
    {
        private static readonly string[] Days =
            { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };

        private static readonly string[] Months =
            { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
              "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" };

        public static string ArabicDate(this DateTime date) =>
            $"{Days[(int)date.DayOfWeek]} {date.Day} {Months[date.Month - 1]} {date.Year}";

        // 09:30 -> "9:30" with the period shown separately ("ص" / "م").
        public static string ClockTime(this DateTime date) => $"{(date.Hour % 12 == 0 ? 12 : date.Hour % 12)}:{date.Minute:D2}";

        public static string Period(this DateTime date) => date.Hour < 12 ? "صباحاً" : "مساءً";
    }
}
