using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime.Notifications;

public interface IRealTimeNotifier
{
    Task SendNotificationsAsync(RealTimeNotification[] userNotifications);
}
