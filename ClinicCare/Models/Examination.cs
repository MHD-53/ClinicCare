namespace ClinicCare.Models
{
    public class Examination
    {
        public int Id { get; set; }

        public int AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;

        public string Diagnosis { get; set; } = string.Empty;
        public string? Prescription { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
