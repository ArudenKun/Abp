using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime;

public class InMemoryOnlineClientStore : IOnlineClientStore
{
    protected ConcurrentDictionary<string, IOnlineClient> Clients { get; } =
        new ConcurrentDictionary<string, IOnlineClient>();

    public virtual Task AddAsync(IOnlineClient client)
    {
        Check.NotNull(client, nameof(client));
        Clients.AddOrUpdate(client.ConnectionId, client, (_, _) => client);
        return Task.CompletedTask;
    }

    public virtual Task<bool> RemoveAsync(string connectionId)
    {
        return TryRemoveAsync(connectionId, _ => { });
    }

    public virtual Task<bool> TryRemoveAsync(string connectionId, Action<IOnlineClient?> clientAction)
    {
        var result = Clients.TryRemove(connectionId, out var client);
        clientAction?.Invoke(client);
        return Task.FromResult(result);
    }

    public virtual Task<bool> TryGetAsync(string connectionId, Action<IOnlineClient?> clientAction)
    {
        var result = Clients.TryGetValue(connectionId, out var client);
        clientAction?.Invoke(client);
        return Task.FromResult(result);
    }

    public virtual Task<bool> ContainsAsync(string connectionId)
    {
        return Task.FromResult(Clients.ContainsKey(connectionId));
    }

    public virtual Task<IReadOnlyList<IOnlineClient>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<IOnlineClient>>(Clients.Values.ToList());
    }

    public virtual Task<IReadOnlyList<IOnlineClient>> GetAllByUserIdAsync(IUserIdentifier userIdentifier)
    {
        Check.NotNull(userIdentifier, nameof(userIdentifier));

        if (userIdentifier.UserId == null)
        {
            return Task.FromResult<IReadOnlyList<IOnlineClient>>(Array.Empty<IOnlineClient>());
        }

        var clients = Clients.Values
            .Where(client =>
                client.UserId == userIdentifier.UserId &&
                client.TenantId == userIdentifier.TenantId
            )
            .ToList();

        return Task.FromResult<IReadOnlyList<IOnlineClient>>(clients);
    }
}
