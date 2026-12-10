using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ClinicCare;
using ClinicCare.Models;

namespace ClinicCare.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        { }
            public DbSet<Patient> Patients { get; set; }
            public DbSet<Specialty> Specialties { get; set; }
            public DbSet<Doctor> Doctors { get; set; }
            public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
            public DbSet<Appointment> Appointments { get; set; }
            public DbSet<Examination> Examinations { get; set; }
            public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder Builder)
        {
            base.OnModelCreating(Builder);

            Builder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            Builder.Entity<Doctor>()
            .HasOne(d => d.Specialty)
            .WithMany(s => s.Doctors)
            .HasForeignKey(d => d.SpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);
        }


    }   
}
