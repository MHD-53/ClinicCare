using ClinicCare.Data;
using ClinicCare.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicCare.Models;

namespace ClinicCare.Controllers
{
    [Authorize(Roles = "Patient")]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public ProfileController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        // يفتح صفحة الملف الشخصي
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _users.GetUserAsync(User);
            var patient = await _db.Patients.FirstAsync(p => p.UserId == user!.Id);

            var model = new ProfileViewModel
            {
                FullName = user!.FullName,
                PhoneNumber = user.PhoneNumber,
                Gender = patient.Gender,
                BloodType = patient.BloodType
            };

            // إذا المريض ما عبّى تاريخ الميلاد، منخليه فاضي
            if (patient.DateOfBirth.Year > 1)
            {
                model.DateOfBirth = patient.DateOfBirth;
            }

            ViewBag.Email = user.Email;
            return View(model);
        }

        // يحفظ التعديلات
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileViewModel model)
        {
            var user = await _users.GetUserAsync(User);
            ViewBag.Email = user!.Email;

            if (model.DateOfBirth > DateTime.Today)
            {
                ModelState.AddModelError("DateOfBirth", "تاريخ الميلاد ما بيكون بالمستقبل");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var patient = await _db.Patients.FirstAsync(p => p.UserId == user.Id);

            // بيانات المستخدم
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            await _users.UpdateAsync(user);

            // بيانات المريض
            patient.DateOfBirth = model.DateOfBirth!.Value;
            patient.Gender = model.Gender;
            patient.BloodType = model.BloodType;
            await _db.SaveChangesAsync();

            TempData["Success"] = "تم حفظ التعديلات";
            return RedirectToAction("Edit");
        }
    }
}