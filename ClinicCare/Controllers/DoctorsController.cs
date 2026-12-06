using ClinicCare.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicCare.Models;
using ClinicCare.Models.Enums;
using ClinicCare.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace ClinicCare.Controllers
{
    public class DoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser> _users;

        public DoctorsController(ApplicationDbContext context, UserManager<ApplicationUser> users)
        {
            _context = context;
            _users = users;
        }

        // ---------- دوال مساعدة ----------

        // يرجع سجل الطبيب المسجّل دخوله حالياً (أو null)
        private async Task<Doctor?> GetCurrentDoctorAsync()
        {
            var userId = _users.GetUserId(User);
            return await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserId == userId);
        }

        // هل لهذا الطبيب أي حجز مع هذا المريض؟
        private async Task<bool> DoctorHasPatientAsync(int doctorId, int patientId)
        {
            return await _context.Appointments
                .AnyAsync(a => a.DoctorId == doctorId && a.PatientId == patientId);
        }

        // ---------- الصفحة العامة ----------

        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null)
                return NotFound();

            return View(doctor);
        }

        // ---------- قائمة حجوزات الطبيب ----------

        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> MyAppointments()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            var list = await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Where(a => a.DoctorId == doctor.Id &&
                           (a.Status == AppointmentStatus.Confirmed ||
                            a.Status == AppointmentStatus.Completed))
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.AppointmentTime)
                .ToListAsync();

            return View(list);
        }

        // ---------- استمارة الكشف ----------

        [Authorize(Roles = "Doctor")]
        [HttpGet]
        public async Task<IActionResult> Examine(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Examination)
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null) return NotFound();

            if (appointment.Status != AppointmentStatus.Confirmed || appointment.Examination != null)
            {
                TempData["Error"] = "لا يمكن إضافة استمارة كشف لهذا الحجز";
                return RedirectToAction("MyAppointments");
            }

            var model = new ExaminationViewModel
            {
                AppointmentId = appointment.Id,
                PatientName = appointment.Patient.User.FullName
            };

            return View(model);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Examine(ExaminationViewModel model)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Examination)
                .FirstOrDefaultAsync(a => a.Id == model.AppointmentId && a.DoctorId == doctor.Id);

            if (appointment == null) return NotFound();

            if (appointment.Status != AppointmentStatus.Confirmed || appointment.Examination != null)
            {
                TempData["Error"] = "لا يمكن إضافة استمارة كشف لهذا الحجز";
                return RedirectToAction("MyAppointments");
            }

            if (!ModelState.IsValid)
            {
                model.PatientName = appointment.Patient.User.FullName;
                return View(model);
            }

            _context.Examinations.Add(new Examination
            {
                AppointmentId = appointment.Id,
                Diagnosis = model.Diagnosis,
                Prescription = model.Prescription,
                Notes = model.Notes
            });

            appointment.Status = AppointmentStatus.Completed;

            _context.Notifications.Add(new Notification
            {
                UserId = appointment.Patient.UserId,
                Title = "تم الكشف",
                Message = $"أضاف {doctor.User.FullName} نتيجة معاينتك بتاريخ {appointment.AppointmentDate:yyyy-MM-dd}"
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "تم حفظ الكشف وإنهاء الحجز";
            return RedirectToAction("MyAppointments");
        }
        // ---------- السجل المرضي ----------

        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> PatientHistory(int patientId)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            if (!await DoctorHasPatientAsync(doctor.Id, patientId))
                return Forbid();

            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null) return NotFound();

            var records = await _context.Examinations
                .Include(e => e.Appointment)
                    .ThenInclude(a => a.Doctor)
                        .ThenInclude(d => d.User)
                .Where(e => e.Appointment.PatientId == patientId)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            ViewBag.Patient = patient;
            return View(records);
        }
        // ---------- إرسال إشعار ----------

        [Authorize(Roles = "Doctor")]
        [HttpGet]
        public async Task<IActionResult> SendNotification(int patientId)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            if (!await DoctorHasPatientAsync(doctor.Id, patientId))
                return Forbid();

            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null) return NotFound();

            return View(new SendNotificationViewModel
            {
                PatientId = patient.Id,
                PatientName = patient.User.FullName
            });
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SendNotification(SendNotificationViewModel model)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor == null) return Forbid();

            if (!await DoctorHasPatientAsync(doctor.Id, model.PatientId))
                return Forbid();

            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == model.PatientId);

            if (patient == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.PatientName = patient.User.FullName;
                return View(model);
            }

            _context.Notifications.Add(new Notification
            {
                UserId = patient.UserId,
                Title = model.Title,
                Message = model.Message
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم إرسال الإشعار للمريض";
            return RedirectToAction("MyAppointments");
        }
    }
}