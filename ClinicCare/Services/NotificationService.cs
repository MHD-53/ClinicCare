using ClinicCare.Data;
using ClinicCare.Models;

namespace ClinicCare.Services
{
    public interface INotificationService
    {
        void Send(string userId, string title, string message);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;

        public NotificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public void Send(string userId, string title, string message)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = userId,
                Title = title,
                Message = message
            });
        }
    }
}