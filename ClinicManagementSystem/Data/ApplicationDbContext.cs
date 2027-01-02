using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<Invoice> Invoices => Set<Invoice>();
        public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<PatientCondition> PatientConditions => Set<PatientCondition>();
        public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
        public DbSet<Prescription> Prescriptions => Set<Prescription>();
        public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
        public DbSet<MedicalAttachment> MedicalAttachments => Set<MedicalAttachment>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Patient>(entity =>
            {
                entity.HasIndex(p => p.MedicalRecordNumber).IsUnique();
                entity.Property(p => p.DateOfBirth).HasColumnType("date");
            });

            builder.Entity<Employee>(entity =>
            {
                entity.Property(e => e.ConsultationFee).HasColumnType("decimal(18,2)");
            });

            builder.Entity<Appointment>(entity =>
            {
                entity.HasOne(a => a.Patient)
                      .WithMany(p => p.Appointments)
                      .HasForeignKey(a => a.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Doctor)
                      .WithMany(e => e.Appointments)
                      .HasForeignKey(a => a.DoctorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.DoctorId, a.AppointmentDateTime });
            });

            builder.Entity<Invoice>(entity =>
            {
                entity.HasIndex(i => i.InvoiceNumber).IsUnique();

                entity.HasOne(i => i.Patient)
                      .WithMany(p => p.Invoices)
                      .HasForeignKey(i => i.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(i => i.Appointment)
                      .WithOne(a => a.Invoice)
                      .HasForeignKey<Invoice>(i => i.AppointmentId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<InvoiceItem>(entity =>
            {
                entity.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");

                entity.HasOne(i => i.Invoice)
                      .WithMany(inv => inv.Items)
                      .HasForeignKey(i => i.InvoiceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Payment>(entity =>
            {
                entity.Property(p => p.Amount).HasColumnType("decimal(18,2)");

                entity.HasOne(p => p.Invoice)
                      .WithMany(i => i.Payments)
                      .HasForeignKey(p => p.InvoiceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.HasOne(u => u.Employee)
                      .WithMany()
                      .HasForeignKey(u => u.EmployeeId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<AuditLog>(entity =>
            {
                entity.HasIndex(l => l.Timestamp);
                entity.HasIndex(l => new { l.EntityType, l.EntityId });
            });

            builder.Entity<PatientCondition>(entity =>
            {
                entity.HasOne(c => c.Patient)
                      .WithMany(p => p.Conditions)
                      .HasForeignKey(c => c.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.PatientId, c.Type });
            });

            builder.Entity<MedicalRecord>(entity =>
            {
                entity.HasOne(r => r.Patient)
                      .WithMany(p => p.MedicalRecords)
                      .HasForeignKey(r => r.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Doctor)
                      .WithMany()
                      .HasForeignKey(r => r.DoctorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Appointment)
                      .WithMany()
                      .HasForeignKey(r => r.AppointmentId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(r => r.PatientId);
            });

            builder.Entity<Prescription>(entity =>
            {
                entity.HasOne(p => p.Patient)
                      .WithMany(p => p.Prescriptions)
                      .HasForeignKey(p => p.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Doctor)
                      .WithMany()
                      .HasForeignKey(p => p.DoctorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Appointment)
                      .WithMany()
                      .HasForeignKey(p => p.AppointmentId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(p => p.PatientId);
            });

            builder.Entity<PrescriptionItem>(entity =>
            {
                entity.HasOne(i => i.Prescription)
                      .WithMany(p => p.Items)
                      .HasForeignKey(i => i.PrescriptionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<MedicalAttachment>(entity =>
            {
                entity.HasOne(a => a.Patient)
                      .WithMany(p => p.Attachments)
                      .HasForeignKey(a => a.PatientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.MedicalRecord)
                      .WithMany(r => r.Attachments)
                      .HasForeignKey(a => a.MedicalRecordId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Notification>(entity =>
            {
                entity.HasOne(n => n.User)
                      .WithMany()
                      .HasForeignKey(n => n.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(n => new { n.UserId, n.IsRead });
            });
        }
    }
}
