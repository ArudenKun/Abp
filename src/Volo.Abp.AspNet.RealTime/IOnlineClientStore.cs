using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Volo.Abp.AspNet.RealTime;

public interface IOnlineClientStore
{
    Task AddAsync(IOnlineClient client);

    Task<bool> RemoveAsync(string connectionId);

    Task<bool> TryRemoveAsync(string connectionId, Action<IOnlineClient?> clientAction);

    Task<bool> TryGetAsync(string connectionId, Action<IOnlineClient?> clientAction);

    Task<bool> ContainsAsync(string connectionId);

    Task<IReadOnlyList<IOnlineClient>> GetAllAsync();

    Task<IReadOnlyList<IOnlineClient>> GetAllByUserIdAsync(IUserIdentifier userIdentifier);
}
