using ClinicCare.Data;
using ClinicCare.Models;
using ClinicCare.Models.Enums;
using ClinicCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Receptionist")]
    public class ReceptionController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly INotificationService _notifier;

        public ReceptionController(ApplicationDbContext db, INotificationService notifier)
        {
            _db = db;
            _notifier = notifier;
        }

        // يعرض كل الحجوزات
        public async Task<IActionResult> Index()
        {
            var list = await _db.Appointments
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .OrderBy(a => a.Status)
                .ThenBy(a => a.AppointmentDate)
                .ThenBy(a => a.AppointmentTime)
                .ToListAsync();

            return View(list);
        }

        // يجلب الحجز مع المريض والطبيب ومستخدميهما
        private Task<Appointment?> LoadAppointmentAsync(int id)
        {
            return _db.Appointments
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        // نص "التاريخ والوقت" يتكرر في الرسائل
        private static string When(Appointment a) =>
            $"{a.AppointmentDate:yyyy-MM-dd} الساعة {a.AppointmentTime:HH:mm}";

        // قبول الحجز
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var appointment = await LoadAppointmentAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Pending)
            {
                appointment.Status = AppointmentStatus.Confirmed;

               await _notifier.SendAsync(appointment.Patient.UserId,
                    "تم تأكيد حجزك",
                    $"تم تأكيد موعدك مع {appointment.Doctor.User.FullName} بتاريخ {When(appointment)}");

                await _notifier.SendAsync(appointment.Doctor.UserId,
                    "حجز جديد مؤكد",
                    $"لديك موعد مع {appointment.Patient.User.FullName} بتاريخ {When(appointment)}");

                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // رفض الحجز
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var appointment = await LoadAppointmentAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Pending)
            {
                appointment.Status = AppointmentStatus.Cancelled;

               await _notifier.SendAsync(appointment.Patient.UserId,
                    "تم رفض حجزك",
                    $"نعتذر، لم يتم قبول حجزك مع {appointment.Doctor.User.FullName} بتاريخ {When(appointment)}. يمكنك اختيار موعد آخر.");

                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // تسجيل دفع كاش
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCash(int id)
        {
            var appointment = await LoadAppointmentAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Confirmed &&
                appointment.PaymentStatus == PaymentStatus.Pending)
            {
                appointment.PaymentStatus = PaymentStatus.PaidCash;
                await _notifier.SendAsync(appointment.Patient.UserId,
                    "تم تسجيل الدفع",
                    $"تم استلام مبلغ {appointment.Doctor.ConsultationFee:N0} نقداً عن موعدك بتاريخ {When(appointment)}");

                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}
