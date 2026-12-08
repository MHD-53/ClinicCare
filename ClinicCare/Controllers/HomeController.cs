using ClinicCare.Models;
using ClinicCare.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace ClinicCare.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index(int? specialtyId, int? doctorId)
        {
            var specialties = await _context.Specialties
                .Include(s => s.Doctors)
                    .ThenInclude(d => d.User)
                .ToListAsync();

            
            if (specialtyId != null || doctorId != null)
            {
                var query = _context.Doctors
                    .Include(d => d.User)
                    .Include(d => d.Specialty)
                    .AsQueryable();

                if (specialtyId != null)
                {
                    query = query.Where(d => d.SpecialtyId == specialtyId);
                }

                if (doctorId != null)
                {
                    query = query.Where(d => d.Id == doctorId);
                }

                ViewBag.Results = await query.ToListAsync();
                ViewBag.SpecialtyId = specialtyId;
                ViewBag.DoctorId = doctorId;
            }

            return View(specialties);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
