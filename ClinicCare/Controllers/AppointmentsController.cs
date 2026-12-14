using ClinicCare.Data;
using ClinicCare.Models;
using ClinicCare.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicCare.Services;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Patient")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly INotificationService _notifier;

        public AppointmentsController(ApplicationDbContext db, UserManager<ApplicationUser> users, INotificationService notifier)
        {
            _db = db;
            _users = users;
            _notifier = notifier;
        }

        // يفتح صفحة الحجز
        [HttpGet]
        public async Task<IActionResult> Create(int doctorId)
        {
            var doctor = await _db.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            if (doctor == null) return NotFound();
            if (doctor.User.LockoutEnd != null && doctor.User.LockoutEnd > DateTimeOffset.UtcNow)
            {
                TempData["Error"] = "هذا الطبيب غير متاح للحجز حالياً";
                return RedirectToAction("Index", "Home");
            }

            return View(doctor);
        }

        // يحفظ الحجز لما المريض يضغط تأكيد
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int doctorId, DateOnly date, TimeOnly time)
        {
            //  الطبيب مو مجمّد
            var doctorFrozen = await _db.Doctors.AnyAsync(d =>
                d.Id == doctorId &&
                d.User.LockoutEnd != null &&
                d.User.LockoutEnd > DateTimeOffset.UtcNow);

            if (doctorFrozen)
            {
                TempData["Error"] = "هذا الطبيب غير متاح للحجز حالياً";
                return RedirectToAction("Index", "Home");
            }
            // 1. التاريخ ما يكون قديم
            if (date < DateOnly.FromDateTime(DateTime.Today))
            {
                TempData["Error"] = "لا يمكنك الحجز في تاريخ قديم";
                return RedirectToAction("Create", new { doctorId });
            }

            // 2. الدكتور بيداوم بهاليوم وبهالوقت
            var day = date.DayOfWeek;
            var doctorWorks = await _db.DoctorSchedules.AnyAsync(s =>
                s.DoctorId == doctorId &&
                s.DayOfWeek == day &&
                time >= s.StartTime &&
                time < s.EndTime);

            if (!doctorWorks)
            {
                TempData["Error"] = "الدكتور لا يعمل في الوقت المحدد";
                return RedirectToAction("Create", new { doctorId });
            }

            // 3. الموعد ما يكون محجوز لحدا تاني
            var alreadyTaken = await _db.Appointments.AnyAsync(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate == date &&
                a.AppointmentTime == time &&
                a.Status != AppointmentStatus.Cancelled);

            if (alreadyTaken)
            {
                TempData["Error"] = "الوقت المحدد محجوز مسبقا , يرجى اختيار وقت اخر";
                return RedirectToAction("Create", new { doctorId });
            }

            
            var userId = _users.GetUserId(User);
            var patient = await _db.Patients.FirstAsync(p => p.UserId == userId);

            // المريض مايكون حاجز بنفس الوقت عند دكتور آخر

            var patientBusy = await _db.Appointments.AnyAsync(a =>
                a.PatientId == patient.Id &&
                a.AppointmentDate == date &&
                a.AppointmentTime == time &&
                a.Status != AppointmentStatus.Cancelled);

            if (patientBusy)
            {
                TempData["Error"] = "عندك حجز ثاني بنفس التاريخ والوقت عند دكتور آخر، اختار وقت مختلف";
                return RedirectToAction("Create", new { doctorId });
            }  

            // 4. نحفظ الحجز
            _db.Appointments.Add(new Appointment
            {
                PatientId = patient.Id,
                DoctorId = doctorId,
                AppointmentDate = date,
                AppointmentTime = time
            });
            await _db.SaveChangesAsync();

            return RedirectToAction("MyAppointments");
        }

        // يعرض حجوزات المريض
        public async Task<IActionResult> MyAppointments()
        {
            var userId = _users.GetUserId(User);

            var list = await _db.Appointments
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.Patient.UserId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(list);
        }

        // إلغاء الحجز
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _users.GetUserId(User);

            var appointment = await _db.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .FirstOrDefaultAsync(a => a.Id == id && a.Patient.UserId == userId);

            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Pending ||
                appointment.Status == AppointmentStatus.Confirmed)
            {
                var wasConfirmed = appointment.Status == AppointmentStatus.Confirmed;
                appointment.Status = AppointmentStatus.Cancelled;

                if (wasConfirmed)
                {
                   await _notifier.SendAsync(appointment.Doctor.UserId,
                        "إلغاء موعد",
                        $"ألغى المريض {appointment.Patient.User.FullName} موعده بتاريخ {appointment.AppointmentDate:yyyy-MM-dd} الساعة {appointment.AppointmentTime:HH:mm}");
                }

                await _db.SaveChangesAsync();
            }

            return RedirectToAction("MyAppointments");
        }

        // يفتح صفحة التعديل
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _users.GetUserId(User);

            var appointment = await _db.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Schedules)
                .FirstOrDefaultAsync(a => a.Id == id && a.Patient.UserId == userId);

            if (appointment == null) return NotFound();

            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Confirmed)
            {
                return RedirectToAction("MyAppointments");
            }

            return View(appointment);
        }

        // يحفظ التعديل
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, DateOnly date, TimeOnly time)
        {
            var userId = _users.GetUserId(User);

            var appointment = await _db.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.Patient.UserId == userId);

            if (appointment == null) return NotFound();

            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Confirmed)
            {
                return RedirectToAction("MyAppointments");
            }
            // الطبيب مو مجمّد
            var doctorFrozen = await _db.Doctors.AnyAsync(d =>
                d.Id == appointment.DoctorId &&
                d.User.LockoutEnd != null &&
                d.User.LockoutEnd > DateTimeOffset.UtcNow);

            if (doctorFrozen)
            {
                TempData["Error"] = "هذا الطبيب غير متاح حالياً، ما بتقدر تعدّل الموعد";
                return RedirectToAction("Edit", new { id });
            }
            // 1. التاريخ مو قديم
            if (date < DateOnly.FromDateTime(DateTime.Today))
            {
                TempData["Error"] = "ما بتقدر تحجز بتاريخ قديم";
                return RedirectToAction("Edit", new { id });
            }

            // 2. الدكتور بيداوم بهاليوم وبهالوقت
            var day = date.DayOfWeek;
            var doctorWorks = await _db.DoctorSchedules.AnyAsync(s =>
                s.DoctorId == appointment.DoctorId &&
                s.DayOfWeek == day &&
                time >= s.StartTime &&
                time < s.EndTime);

            if (!doctorWorks)
            {
                TempData["Error"] = "الدكتور ما بيداوم بهاليوم أو بهالوقت";
                return RedirectToAction("Edit", new { id });
            }

            // 3. الموعد مو محجوز لحدا تاني
            var alreadyTaken = await _db.Appointments.AnyAsync(a =>
                a.Id != id &&
                a.DoctorId == appointment.DoctorId &&
                a.AppointmentDate == date &&
                a.AppointmentTime == time &&
                a.Status != AppointmentStatus.Cancelled);

            if (alreadyTaken)
            {
                TempData["Error"] = "هاد الموعد محجوز، اختار وقت تاني";
                return RedirectToAction("Edit", new { id });
            }
            //  المريض ما يكون عنده حجز بنفس الوقت عند دكتور تاني
            var patientBusy = await _db.Appointments.AnyAsync(a =>
                a.Id != id &&
                a.PatientId == appointment.PatientId &&
                a.AppointmentDate == date &&
                a.AppointmentTime == time &&
                a.Status != AppointmentStatus.Cancelled);

            if (patientBusy)
            {
                TempData["Error"] = "عندك حجز ثاني بنفس التاريخ والوقت، اختار وقت مختلف";
                return RedirectToAction("Edit", new { id });
            }

            // 4. نحفظ الموعد الجديد
            appointment.AppointmentDate = date;
            appointment.AppointmentTime = time;
            appointment.Status = AppointmentStatus.Pending;
            appointment.ReminderSent = false;
            await _db.SaveChangesAsync();

            return RedirectToAction("MyAppointments");
        }
    }
}