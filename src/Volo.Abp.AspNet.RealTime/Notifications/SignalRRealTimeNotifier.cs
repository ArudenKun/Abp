using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.Extensions.Logging;
using Volo.Abp.AspNet.RealTime.Hubs;

namespace Volo.Abp.AspNet.RealTime.Notifications;

/// <summary>
/// Sends real-time notifications to online users via the SignalR <see cref="AbpCommonHub"/>.
/// </summary>
public class SignalRRealTimeNotifier : IRealTimeNotifier
{
    private readonly IOnlineClientManager _onlineClientManager;
    private readonly ILogger<SignalRRealTimeNotifier> _logger;

    public SignalRRealTimeNotifier(
        IOnlineClientManager onlineClientManager,
        ILogger<SignalRRealTimeNotifier> logger
    )
    {
        _onlineClientManager = onlineClientManager;
        _logger = logger;
    }

    public virtual async Task SendNotificationsAsync(RealTimeNotification[] userNotifications)
    {
        Check.NotNull(userNotifications, nameof(userNotifications));

        foreach (var userNotification in userNotifications)
        {
            try
            {
                var onlineClients = await _onlineClientManager
                    .GetAllByUserIdAsync(userNotification)
                    .ConfigureAwait(false);

                var hubContext = GlobalHost.ConnectionManager.GetHubContext<AbpCommonHub>();

                foreach (var onlineClient in onlineClients)
                {
                    dynamic signalRClient = hubContext.Clients.Client(onlineClient.ConnectionId);

                    if (signalRClient == null)
                    {
                        _logger.LogDebug(
                            "Can not get user {UserId} with connectionId {ConnectionId} from SignalR hub!",
                            userNotification.UserId,
                            onlineClient.ConnectionId
                        );
                        continue;
                    }

                    await signalRClient
                        .getNotification(userNotification)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not send notification '{NotificationName}' to user {UserId}",
                    userNotification.NotificationName,
                    userNotification.UserId
                );
            }
        }
    }
}
