using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ClinicCare.Hubs
{
    [Authorize]
    public class NotificationHub : Hub { }
}