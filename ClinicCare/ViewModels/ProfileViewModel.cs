using System.ComponentModel.DataAnnotations;

namespace ClinicCare.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "الاسم مطلوب"), MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "تاريخ الميلاد مطلوب"), DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Required(ErrorMessage = "اختر الجنس")]
        public string Gender { get; set; } = string.Empty;

        public string? BloodType { get; set; }
    }
}