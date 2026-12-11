namespace ClinicCare
{
    // دوال مساعدة للعرض فقط (ترجمة أسماء الأيام + اختيار صورة التخصص)
    public static class UiHelpers
    {
        public static string Ar(this DayOfWeek day) => day switch
        {
            DayOfWeek.Saturday => "السبت",
            DayOfWeek.Sunday => "الأحد",
            DayOfWeek.Monday => "الاثنين",
            DayOfWeek.Tuesday => "الثلاثاء",
            DayOfWeek.Wednesday => "الأربعاء",
            DayOfWeek.Thursday => "الخميس",
            DayOfWeek.Friday => "الجمعة",
            _ => day.ToString()
        };

        // الصورة حسب اسم التخصص، وإذا ما انعرف الاسم بنستخدم صورة عامة
        public static string SpecialtyImage(string? name)
        {
            var n = name ?? "";
            if (n.Contains("قلب")) return "~/img/spec-heart.svg";
            if (n.Contains("جلد")) return "~/img/spec-skin.svg";
            if (n.Contains("طفل") || n.Contains("أطفال") || n.Contains("اطفال")) return "~/img/spec-kids.svg";
            return "~/img/spec-default.svg";
        }

        public static string Initial(string? name)
        {
            var n = (name ?? "").Replace("د.", "").Trim();
            return n.Length > 0 ? n.Substring(0, 1) : "؟";
        }
    }
}
