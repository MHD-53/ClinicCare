using ClinicCare.Data;
using ClinicCare.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicCare.Services
{
    public class ReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(IServiceScopeFactory scopeFactory,
                               IConfiguration config,
                               ILogger<ReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalMinutes = _config.GetValue<int>("Reminders:CheckIntervalMinutes", 1);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SendDueRemindersAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "حدث خطأ أثناء إرسال تذكيرات المواعيد");
                }

                await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
            }
        }

        private async Task SendDueRemindersAsync(CancellationToken ct)
        {
            var hoursBefore = _config.GetValue<int>("Reminders:HoursBefore", 24);

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var notifier = scope.ServiceProvider.GetRequiredService<INotificationService>();

            var now = DateTime.Now;
            var limit = now.AddHours(hoursBefore);

            var fromDate = DateOnly.FromDateTime(now);
            var toDate = DateOnly.FromDateTime(limit);

            var candidates = await db.Appointments
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Where(a => a.Status == AppointmentStatus.Confirmed
                         && !a.ReminderSent
                         && a.AppointmentDate >= fromDate
                         && a.AppointmentDate <= toDate)
                .ToListAsync(ct);

            var sentCount = 0;

            foreach (var a in candidates)
            {
                var appointmentAt = a.AppointmentDate.ToDateTime(a.AppointmentTime);
                if (appointmentAt <= now || appointmentAt > limit)
                    continue;

                var when = $"{a.AppointmentDate:yyyy-MM-dd} الساعة {a.AppointmentTime:HH:mm}";

               await notifier.SendAsync(a.Patient.UserId,
                    "تذكير بموعدك",
                    $"لديك موعد مع {a.Doctor.User.FullName} بتاريخ {when}");

               await notifier.SendAsync(a.Doctor.UserId,
                    "تذكير بموعد قادم",
                    $"لديك موعد مع {a.Patient.User.FullName} بتاريخ {when}");

                a.ReminderSent = true;
                sentCount++;
            }

            if (sentCount > 0)
            {
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("تم إرسال تذكير لـ {Count} موعد", sentCount);
            }
        }
    }
}