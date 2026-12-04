using ClinicCare.Data;
using ClinicCare.Models;
using ClinicCare.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Patient")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public AppointmentsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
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

            return View(doctor);
        }

        // يحفظ الحجز لما المريض يضغط تأكيد
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int doctorId, DateOnly date, TimeOnly time)
        {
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

            // 4. نحفظ الحجز
            var userId = _users.GetUserId(User);
            var patient = await _db.Patients.FirstAsync(p => p.UserId == userId);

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
    }
}