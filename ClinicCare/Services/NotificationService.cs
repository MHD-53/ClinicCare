using ClinicCare.Data;
using ClinicCare.Hubs;
using ClinicCare.Models;
using Microsoft.AspNetCore.SignalR;

namespace ClinicCare.Services
{
    public interface INotificationService
    {
        Task SendAsync(string userId, string title, string message);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHubContext<NotificationHub> _hub;

        public NotificationService(ApplicationDbContext db, IHubContext<NotificationHub> hub)
        {
            _db = db;
            _hub = hub;
        }

        public async Task SendAsync(string userId, string title, string message)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = userId,
                Title = title,
                Message = message
            });

            await _hub.Clients.User(userId).SendAsync("ReceiveNotification", title, message);
        }
    }
}