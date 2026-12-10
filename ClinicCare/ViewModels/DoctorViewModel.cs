using System.ComponentModel.DataAnnotations;

namespace ClinicCare.ViewModels
{
    // نموذج إضافة طبيب جديد
    public class DoctorCreateViewModel
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? PhoneNumber { get; set; }

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "اختر التخصص")]
        public int? SpecialtyId { get; set; }

        [Range(0, 1000000)]
        public decimal ConsultationFee { get; set; }

        public string? Bio { get; set; }
    }

    // نموذج تعديل بيانات طبيب (بدون الإيميل وكلمة المرور)
    public class DoctorEditViewModel
    {
        public int Id { get; set; }

        // للعرض فقط
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "اختر التخصص")]
        public int? SpecialtyId { get; set; }

        [Range(0, 1000000)]
        public decimal ConsultationFee { get; set; }

        public string? Bio { get; set; }
    }
}



