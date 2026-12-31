using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime;

public class OnlineClientManager : IOnlineClientManager
{
    protected IOnlineClientStore Store { get; }

    public event EventHandler<OnlineClientEventArgs>? ClientConnected;

    public event EventHandler<OnlineClientEventArgs>? ClientDisconnected;

    public event EventHandler<OnlineUserEventArgs>? UserConnected;

    public event EventHandler<OnlineUserEventArgs>? UserDisconnected;

    public OnlineClientManager(IOnlineClientStore store)
    {
        Store = Check.NotNull(store, nameof(store));
    }

    public virtual async Task AddAsync(IOnlineClient client)
    {
        Check.NotNull(client, nameof(client));

        var user = client.ToUserIdentifierOrNull();

        if (user != null && !await this.IsOnlineAsync(user).ConfigureAwait(false))
        {
            InvokeSafely(UserConnected, this, new OnlineUserEventArgs(user, client));
        }

        await Store.AddAsync(client).ConfigureAwait(false);
        InvokeSafely(ClientConnected, this, new OnlineClientEventArgs(client));
    }

    public virtual async Task<bool> RemoveAsync(string connectionId)
    {
        IOnlineClient? client = null;

        var removed = await Store.TryRemoveAsync(connectionId, value => client = value)
            .ConfigureAwait(false);

        if (!removed || client == null)
        {
            return false;
        }

        var user = client.ToUserIdentifierOrNull();
        if (user != null && !await this.IsOnlineAsync(user).ConfigureAwait(false))
        {
            InvokeSafely(UserDisconnected, this, new OnlineUserEventArgs(user, client));
        }

        InvokeSafely(ClientDisconnected, this, new OnlineClientEventArgs(client));
        return true;
    }

    public virtual async Task<IOnlineClient?> GetByConnectionIdOrNullAsync(string connectionId)
    {
        IOnlineClient? client = null;
        await Store.TryGetAsync(connectionId, value => client = value).ConfigureAwait(false);
        return client;
    }

    public virtual Task<IReadOnlyList<IOnlineClient>> GetAllClientsAsync()
    {
        return Store.GetAllAsync();
    }

    public virtual Task<IReadOnlyList<IOnlineClient>> GetAllByUserIdAsync(IUserIdentifier user)
    {
        Check.NotNull(user, nameof(user));

        return Store.GetAllByUserIdAsync(new UserIdentifier(user.TenantId, user.UserId));
    }

    protected static void InvokeSafely<TEventArgs>(
        EventHandler<TEventArgs>? handler,
        object sender,
        TEventArgs args
    )
        where TEventArgs : EventArgs
    {
        try
        {
            handler?.Invoke(sender, args);
        }
        catch
        {
            // Legacy ABP behavior: a failing event handler should not break connection tracking.
        }
    }
}
