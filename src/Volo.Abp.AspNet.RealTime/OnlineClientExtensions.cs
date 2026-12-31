using System.Linq;
using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime;

public static class OnlineClientExtensions
{
    public static IUserIdentifier? ToUserIdentifierOrNull(this IOnlineClient onlineClient)
    {
        Check.NotNull(onlineClient, nameof(onlineClient));

        if (onlineClient.UserId == null)
        {
            return null;
        }

        return new UserIdentifier(onlineClient.TenantId, onlineClient.UserId);
    }

    public static async Task<bool> IsOnlineAsync(
        this IOnlineClientManager onlineClientManager,
        IUserIdentifier user
    )
    {
        Check.NotNull(onlineClientManager, nameof(onlineClientManager));
        var clients = await onlineClientManager.GetAllByUserIdAsync(user).ConfigureAwait(false);
        return clients.Any();
    }

    public static Task<bool> RemoveAsync(
        this IOnlineClientManager onlineClientManager,
        IOnlineClient client
    )
    {
        Check.NotNull(onlineClientManager, nameof(onlineClientManager));
        Check.NotNull(client, nameof(client));
        return onlineClientManager.RemoveAsync(client.ConnectionId);
    }
}
