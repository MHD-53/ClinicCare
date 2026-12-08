using ClinicCare.Data;
using ClinicCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Patient")]
    public class MedicalRecordsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public MedicalRecordsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _users.GetUserId(User);

            var list = await _db.Examinations
                .Include(e => e.Appointment.Doctor.User)
                .Include(e => e.Appointment.Doctor.Specialty)
                .Where(e => e.Appointment.Patient.UserId == userId)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return View(list);
        }
    }
}