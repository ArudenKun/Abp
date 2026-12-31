using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime;

public interface IOnlineClientManager
{
    event EventHandler<OnlineClientEventArgs>? ClientConnected;

    event EventHandler<OnlineClientEventArgs>? ClientDisconnected;

    event EventHandler<OnlineUserEventArgs>? UserConnected;

    event EventHandler<OnlineUserEventArgs>? UserDisconnected;

    Task AddAsync(IOnlineClient client);

    Task<bool> RemoveAsync(string connectionId);

    Task<IOnlineClient?> GetByConnectionIdOrNullAsync(string connectionId);

    Task<IReadOnlyList<IOnlineClient>> GetAllClientsAsync();

    Task<IReadOnlyList<IOnlineClient>> GetAllByUserIdAsync(IUserIdentifier user);
}
