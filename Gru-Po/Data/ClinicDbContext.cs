using gru_po.Models;
using Microsoft.EntityFrameworkCore;

namespace gru_po.Data
{
    public class ClinicDbContext : DbContext
    {
        public ClinicDbContext(DbContextOptions<ClinicDbContext> options) : base(options) { }

        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Doctor> Doctors => Set<Doctor>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<Consultation> Consultations => Set<Consultation>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Patient>(e =>
            {
                e.ToTable("patients");
                e.HasKey(p => p.Id);
                e.Property(p => p.Id).HasColumnName("patient_id");
                e.Property(p => p.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
                e.Property(p => p.DateOfBirth).HasColumnName("date_of_birth").HasColumnType("date");
                e.Property(p => p.Gender).HasColumnName("gender").HasMaxLength(20).IsRequired();
                e.Property(p => p.Phone).HasColumnName("phone").HasMaxLength(30).IsRequired();
                e.Property(p => p.Address).HasColumnName("address").HasMaxLength(255);
                e.Property(p => p.Notes).HasColumnName("notes");
                e.Ignore(p => p.Age);
            });

            modelBuilder.Entity<Doctor>(e =>
            {
                e.ToTable("doctors");
                e.HasKey(d => d.Id);
                e.Property(d => d.Id).HasColumnName("doctor_id");
                e.Property(d => d.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
                e.Property(d => d.Specialization).HasColumnName("specialization").HasMaxLength(100).IsRequired();
                e.Property(d => d.Phone).HasColumnName("phone").HasMaxLength(30).IsRequired();
                e.Property(d => d.Email).HasColumnName("email").HasMaxLength(150);
                e.Property(d => d.IsActive).HasColumnName("is_active");

                e.OwnsMany(d => d.Availability, a =>
                {
                    a.ToTable("doctor_availability");
                    a.WithOwner().HasForeignKey("doctor_id");
                    a.Property<int>("AvailabilityId").HasColumnName("availability_id");
                    a.HasKey("AvailabilityId");
                    a.Property(s => s.Day).HasColumnName("day_of_week").HasConversion<string>().HasMaxLength(16);
                    a.Property(s => s.StartTime).HasColumnName("start_time");
                    a.Property(s => s.EndTime).HasColumnName("end_time");
                });
            });

            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("users");
                e.HasKey(u => u.Id);
                e.Property(u => u.Id).HasColumnName("user_id");
                e.Property(u => u.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
                e.Property(u => u.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
                e.Property(u => u.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20);
                e.Property(u => u.DoctorId).HasColumnName("doctor_id");
                e.Property(u => u.PatientId).HasColumnName("patient_id");
            });

            modelBuilder.Entity<Appointment>(e =>
            {
                e.ToTable("appointments");
                e.HasKey(a => a.Id);
                e.Property(a => a.Id).HasColumnName("appointment_id");
                e.Property(a => a.PatientId).HasColumnName("patient_id");
                e.Property(a => a.DoctorId).HasColumnName("doctor_id");
                e.Property(a => a.AppointmentDate).HasColumnName("appointment_date");
                e.Property(a => a.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
                e.Property(a => a.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                e.Property(a => a.CreatedAt).HasColumnName("created_at");
                e.Property(a => a.UpdatedAt).HasColumnName("updated_at");
            });

            modelBuilder.Entity<Consultation>(e =>
            {
                e.ToTable("consultations");
                e.HasKey(c => c.Id);
                e.Property(c => c.Id).HasColumnName("consultation_id");
                e.Property(c => c.PatientId).HasColumnName("patient_id");
                e.Property(c => c.DoctorId).HasColumnName("doctor_id");
                e.Property(c => c.AppointmentId).HasColumnName("appointment_id");
                e.HasIndex(c => c.AppointmentId).IsUnique();
                e.Property(c => c.ConsultationDate).HasColumnName("consultation_date");
                e.Property(c => c.Diagnosis).HasColumnName("diagnosis").HasMaxLength(500).IsRequired();
                e.Property(c => c.TreatmentNotes).HasColumnName("treatment_notes").IsRequired();
                e.Property(c => c.CreatedAt).HasColumnName("created_at");
            });
        }
    }
}
