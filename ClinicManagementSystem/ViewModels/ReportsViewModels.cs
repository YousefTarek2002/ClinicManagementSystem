namespace ClinicManagementSystem.ViewModels
{
    public class ReportsViewModel
    {
        public List<string> MonthLabels { get; set; } = new();
        public List<decimal> RevenueSeries { get; set; } = new();
        public List<int> NewPatientsSeries { get; set; } = new();

        public List<string> AppointmentStatusLabels { get; set; } = new();
        public List<int> AppointmentStatusSeries { get; set; } = new();

        public List<DoctorPerformanceRow> TopDoctors { get; set; } = new();

        public int TotalPatients { get; set; }
        public int TotalAppointmentsThisMonth { get; set; }
        public decimal TotalRevenueThisMonth { get; set; }
        public decimal TotalOutstanding { get; set; }
    }

    public class DoctorPerformanceRow
    {
        public string DoctorName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public int AppointmentsCount { get; set; }
        public int CompletedCount { get; set; }
        public decimal Revenue { get; set; }
    }
}
