using System.ComponentModel.DataAnnotations;
namespace ClinicCare.ViewModels
{
        public class ExaminationViewModel
        {
            public int AppointmentId { get; set; }

            public string? PatientName { get; set; }

            [Required(ErrorMessage = "التشخيص مطلوب")]
            [Display(Name = "التشخيص")]
            public string Diagnosis { get; set; } = string.Empty;

            [Display(Name = "الوصفة الطبية")]
            public string? Prescription { get; set; }

            [Display(Name = "ملاحظات")]
            public string? Notes { get; set; }
        }
}