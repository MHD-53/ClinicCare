using System.ComponentModel.DataAnnotations;

namespace ClinicCare.ViewModels
{
    // دوام يوم واحد (صف واحد في الفورم لكل يوم)
    public class DayScheduleInput
    {
        public DayOfWeek DayOfWeek { get; set; }
        public bool IsWorking { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }

        // ترتيب الأيام في الفورم: من السبت إلى الجمعة
        public static readonly DayOfWeek[] WeekOrder =
        {
            DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
            DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
        };

        // أسبوع افتراضي: كل الأيام غير مفعّلة، والأوقات المقترحة 9 - 17
        public static List<DayScheduleInput> DefaultWeek() =>
            WeekOrder.Select(d => new DayScheduleInput
            {
                DayOfWeek = d,
                IsWorking = false,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            }).ToList();

        // يضمن وجود 7 أيام بدون تكرار (حتى لو وصلت القائمة ناقصة من الفورم)
        public static List<DayScheduleInput> Normalize(List<DayScheduleInput>? posted)
        {
            if (posted != null
                && posted.Count == 7
                && posted.Select(p => p.DayOfWeek).Distinct().Count() == 7)
                return posted;

            var week = DefaultWeek();
            if (posted == null) return week;

            foreach (var p in posted)
            {
                var slot = week.FirstOrDefault(w => w.DayOfWeek == p.DayOfWeek);
                if (slot == null) continue;
                slot.IsWorking = p.IsWorking;
                slot.StartTime = p.StartTime;
                slot.EndTime = p.EndTime;
            }
            return week;
        }
    }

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

        // أوقات الدوام
        public List<DayScheduleInput> Schedule { get; set; } = DayScheduleInput.DefaultWeek();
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

        // أوقات الدوام
        public List<DayScheduleInput> Schedule { get; set; } = DayScheduleInput.DefaultWeek();
    }
}
