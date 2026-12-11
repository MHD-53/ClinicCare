using ClinicCare.Data;
using ClinicCare.Models;
using ClinicCare.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Manager")]
    public class ManagerDoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ManagerDoctorsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ---------- عرض الأطباء ----------
        public async Task<IActionResult> Index()
        {
            // Include = جلب الجداول المرتبطة (JOIN)
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .ToListAsync();

            return View(doctors);
        }

        // ---------- إضافة طبيب ----------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSpecialtiesAsync();
            return View(new DoctorCreateViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorCreateViewModel model)
        {
            model.Schedule = DayScheduleInput.Normalize(model.Schedule);
            ValidateSchedule(model.Schedule);

            if (!ModelState.IsValid)
            {
                await LoadSpecialtiesAsync(model.SpecialtyId);
                return View(model);
            }

            // 1) إنشاء حساب Identity للطبيب
            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                await LoadSpecialtiesAsync(model.SpecialtyId);
                return View(model);
            }

            // 2) إعطاؤه دور Doctor (يجب أن يكون الدور موجودًا في قاعدة البيانات)
            await _userManager.AddToRoleAsync(user, "Doctor");

            // 3) إنشاء سجل الطبيب في جدول Doctors
            try
            {
                var doctor = new Doctor
                {
                    UserId = user.Id,
                    SpecialtyId = model.SpecialtyId!.Value,
                    ConsultationFee = model.ConsultationFee,
                    Bio = model.Bio,
                    // أوقات الدوام تُحفظ مع الطبيب في نفس SaveChanges
                    Schedules = ToScheduleEntities(model.Schedule)
                };

                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // إن فشل الحفظ نحذف الحساب حتى لا يبقى مستخدم بلا سجل طبيب
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError("", "تعذر حفظ بيانات الطبيب");
                await LoadSpecialtiesAsync(model.SpecialtyId);
                return View(model);
            }

            TempData["Success"] = "تمت إضافة الطبيب";
            return RedirectToAction(nameof(Index));
        }

        // ---------- تعديل طبيب ----------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null) return NotFound();

            var model = new DoctorEditViewModel
            {
                Id = doctor.Id,
                Email = doctor.User.Email ?? "",
                FullName = doctor.User.FullName,
                PhoneNumber = doctor.User.PhoneNumber,
                SpecialtyId = doctor.SpecialtyId,
                ConsultationFee = doctor.ConsultationFee,
                Bio = doctor.Bio,
                Schedule = BuildScheduleInputs(doctor.Schedules)
            };

            await LoadSpecialtiesAsync(model.SpecialtyId);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DoctorEditViewModel model)
        {
            model.Schedule = DayScheduleInput.Normalize(model.Schedule);
            ValidateSchedule(model.Schedule);

            if (!ModelState.IsValid)
            {
                await LoadSpecialtiesAsync(model.SpecialtyId);
                return View(model);
            }

            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == model.Id);

            if (doctor == null) return NotFound();

            // نعدّل الكائنات المحمّلة، ثم SaveChanges يحفظ كل التغييرات معًا
            doctor.User.FullName = model.FullName;
            doctor.User.PhoneNumber = model.PhoneNumber;
            doctor.SpecialtyId = model.SpecialtyId!.Value;
            doctor.ConsultationFee = model.ConsultationFee;
            doctor.Bio = model.Bio;

            // نستبدل أوقات الدوام القديمة بالجديدة
            _context.DoctorSchedules.RemoveRange(doctor.Schedules);
            foreach (var s in ToScheduleEntities(model.Schedule))
            {
                s.DoctorId = doctor.Id;
                _context.DoctorSchedules.Add(s);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "تم تحديث البيانات";
            return RedirectToAction(nameof(Index));
        }

        // ---------- حذف طبيب ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null) return NotFound();

            // لا يمكن حذف طبيب لديه حجوزات (OnDelete Restrict في الـ DbContext)
            bool hasAppointments = await _context.Appointments
                .AnyAsync(a => a.DoctorId == id);

            if (hasAppointments)
            {
                TempData["Error"] = "لا يمكن حذف طبيب لديه حجوزات، استخدم التجميد بدلًا من الحذف";
                return RedirectToAction(nameof(Index));
            }

            var user = doctor.User;

            _context.Doctors.Remove(doctor);
            await _context.SaveChangesAsync();

            // بعد حذف سجل الطبيب نحذف حساب Identity الخاص به
            await _userManager.DeleteAsync(user);

            TempData["Success"] = "تم حذف الطبيب";
            return RedirectToAction(nameof(Index));
        }

        // ---------- تجميد / إلغاء تجميد ----------
        // نستخدم خاصية القفل (Lockout) الجاهزة في Identity بدون إضافة أعمدة
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFreeze(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null) return NotFound();

            var user = doctor.User;

            if (await _userManager.IsLockedOutAsync(user))
            {
                // إلغاء التجميد
                await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["Success"] = "تم إلغاء تجميد الحساب";
            }
            else
            {
                // تجميد دائم حتى يلغيه المدير
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                TempData["Success"] = "تم تجميد الحساب";
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------- دوال مساعدة لأوقات الدوام ----------

        // يتحقق من أن اليوم المفعّل له وقت بداية ونهاية، وأن النهاية بعد البداية
        private void ValidateSchedule(List<DayScheduleInput> schedule)
        {
            for (int i = 0; i < schedule.Count; i++)
            {
                var day = schedule[i];
                if (!day.IsWorking) continue;

                if (day.StartTime == null)
                    ModelState.AddModelError($"Schedule[{i}].StartTime", "حدد وقت البداية");

                if (day.EndTime == null)
                    ModelState.AddModelError($"Schedule[{i}].EndTime", "حدد وقت النهاية");
                else if (day.StartTime != null && day.EndTime <= day.StartTime)
                    ModelState.AddModelError($"Schedule[{i}].EndTime", "وقت النهاية يجب أن يكون بعد البداية");
            }
        }

        // يحوّل صفوف الفورم إلى كائنات DoctorSchedule (الأيام المفعّلة فقط)
        private static List<DoctorSchedule> ToScheduleEntities(List<DayScheduleInput> schedule)
        {
            return schedule
                .Where(d => d.IsWorking && d.StartTime.HasValue && d.EndTime.HasValue)
                .Select(d => new DoctorSchedule
                {
                    DayOfWeek = d.DayOfWeek,
                    StartTime = d.StartTime!.Value,
                    EndTime = d.EndTime!.Value
                })
                .ToList();
        }

        // يبني صفوف الفورم من الدوام المحفوظ في قاعدة البيانات
        private static List<DayScheduleInput> BuildScheduleInputs(IEnumerable<DoctorSchedule> saved)
        {
            var week = DayScheduleInput.DefaultWeek();
            foreach (var day in week)
            {
                var s = saved
                    .Where(x => x.DayOfWeek == day.DayOfWeek)
                    .OrderBy(x => x.StartTime)
                    .FirstOrDefault();

                if (s == null) continue;
                day.IsWorking = true;
                day.StartTime = s.StartTime;
                day.EndTime = s.EndTime;
            }
            return week;
        }

        // قائمة التخصصات للقائمة المنسدلة في صفحتي Create و Edit
        private async Task LoadSpecialtiesAsync(int? selectedId = null)
        {
            var specialties = await _context.Specialties.ToListAsync();
            ViewBag.Specialties = new SelectList(specialties, "Id", "Name", selectedId);
        }
    }
}

