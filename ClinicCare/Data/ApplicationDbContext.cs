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
        
    }   
}
