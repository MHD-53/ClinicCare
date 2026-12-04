using ClinicCare.Data;
using ClinicCare.Models.Enums;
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

        public ReceptionController(ApplicationDbContext db)
        {
            _db = db;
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

        // قبول الحجز
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var appointment = await _db.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Pending)
            {
                appointment.Status = AppointmentStatus.Confirmed;
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // رفض الحجز
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var appointment = await _db.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Pending)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // تسجيل دفع كاش
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCash(int id)
        {
            var appointment = await _db.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Confirmed &&
                appointment.PaymentStatus == PaymentStatus.Pending)
            {
                appointment.PaymentStatus = PaymentStatus.PaidCash;
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}   