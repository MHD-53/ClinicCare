using System.ComponentModel.DataAnnotations;


namespace ClinicCare.Models
{
    public class Patient
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;   // string لأن Id في Identity نصّي
        public ApplicationUser User { get; set; } = null!;

        public DateTime DateOfBirth { get; set; }
        [MaxLength(10)]
        public string Gender { get; set; } = string.Empty;
        [MaxLength(5)]
        public string? BloodType { get; set; }

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
