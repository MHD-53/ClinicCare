using System.ComponentModel.DataAnnotations;

namespace ClinicCare.ViewModels
{
        public class SendNotificationViewModel
        {
            public int PatientId { get; set; }

            public string? PatientName { get; set; }

            [Required(ErrorMessage = "العنوان مطلوب")]
            [MaxLength(150)]
            [Display(Name = "العنوان")]
            public string Title { get; set; } = string.Empty;

            [Required(ErrorMessage = "نص الإشعار مطلوب")]
            [Display(Name = "الرسالة")]
            public string Message { get; set; } = string.Empty;
        }
}
