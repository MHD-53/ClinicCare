using ClinicCare.Services;
using ClinicCare.Data;
using ClinicCare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClinicCare.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddHostedService<ReminderService>();
builder.Services.AddSignalR();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<NotificationHub>("/hubs/notifications");

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    // إنشاء الأدوار إن لم تكن موجودة
    string[] roles = { "Patient", "Doctor", "Receptionist", "Manager" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    async Task<ApplicationUser> EnsureUser(string email, string name, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = name
        };
        var result = await userManager.CreateAsync(user, "Test123+");
        if (!result.Succeeded)
            throw new Exception(string.Join(" | ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    // موظف الاستقبال والمدير
    await EnsureUser("rece@clinic.com", "موظف الاستقبال", "Receptionist");
    await EnsureUser("manager@clinic.com", "مدير النظام", "Manager");

    // التخصصات
    if (!db.Specialties.Any())
    {
        db.Specialties.AddRange(
            new Specialty { Name = "القلبية", Description = "أمراض القلب" },
            new Specialty { Name = "الجلدية", Description = "أمراض الجلد" },
            new Specialty { Name = "الأطفال", Description = "طب الأطفال" });
        await db.SaveChangesAsync();
    }

    // الأطباء
    var doctors = new[]
    {
    (Email: "doctor1@clinic.com", Name: "د. أحمد", Spec: "القلبية", Fee: 50000m),
    (Email: "doctor2@clinic.com", Name: "د. سارة", Spec: "الجلدية", Fee: 40000m),
    (Email: "doctor3@clinic.com", Name: "د. خالد", Spec: "الأطفال", Fee: 35000m),
};
    foreach (var d in doctors)
    {
        var user = await EnsureUser(d.Email, d.Name, "Doctor");
        if (!db.Doctors.Any(x => x.UserId == user.Id))
        {
            var spec = db.Specialties.First(s => s.Name == d.Spec);
            db.Doctors.Add(new Doctor
            {
                UserId = user.Id,
                SpecialtyId = spec.Id,
                ConsultationFee = d.Fee,
                Bio = "طبيب تجريبي"
            });
        }
    }

    // المرضى
    var patients = new[]
    {
    (Email: "patient1@clinic.com", Name: "ليلى"),
    (Email: "patient2@clinic.com", Name: "عمر"),
    (Email: "patient3@clinic.com", Name: "نور"),
};
    foreach (var p in patients)
    {
        var user = await EnsureUser(p.Email, p.Name, "Patient");
        if (!db.Patients.Any(x => x.UserId == user.Id))
        {
            db.Patients.Add(new Patient
            {
                UserId = user.Id,
                DateOfBirth = new DateTime(1995, 1, 1),
                Gender = "Female",
                BloodType = "O+"
            });
        }
    }
    await db.SaveChangesAsync();
}

app.Run();
