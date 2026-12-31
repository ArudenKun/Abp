using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Volo.Abp.AspNet.RealTime.Hubs;

/// <summary>
/// Common hub used by ABP to track online clients connected through SignalR.
/// </summary>
public class AbpCommonHub : AbpHubBase
{
    private readonly IOnlineClientManager _onlineClientManager;
    private readonly IOnlineClientInfoProvider _onlineClientInfoProvider;
    private readonly ILogger<AbpCommonHub> _logger;

    public AbpCommonHub(
        IOnlineClientManager onlineClientManager,
        IOnlineClientInfoProvider onlineClientInfoProvider,
        ILogger<AbpCommonHub> logger
    )
    {
        _onlineClientManager = onlineClientManager;
        _onlineClientInfoProvider = onlineClientInfoProvider;
        _logger = logger;
    }

    public virtual void Register()
    {
        _logger.LogDebug(
            "A client is registered: {ConnectionId}",
            Context?.ConnectionId
        );
    }

    public override async Task OnConnected()
    {
        await base.OnConnected().ConfigureAwait(false);

        var client = _onlineClientInfoProvider.CreateClientForCurrentConnection(Context);
        _logger.LogDebug("A client is connected: {Client}", client);

        await _onlineClientManager.AddAsync(client).ConfigureAwait(false);
    }

    public override async Task OnReconnected()
    {
        await base.OnReconnected().ConfigureAwait(false);

        var client = await _onlineClientManager
            .GetByConnectionIdOrNullAsync(Context.ConnectionId)
            .ConfigureAwait(false);

        if (client == null)
        {
            client = _onlineClientInfoProvider.CreateClientForCurrentConnection(Context);
            await _onlineClientManager.AddAsync(client).ConfigureAwait(false);
            _logger.LogDebug("A client is connected (on reconnected event): {Client}", client);
        }
        else
        {
            _logger.LogDebug("A client is reconnected: {Client}", client);
        }
    }

    public override async Task OnDisconnected(bool stopCalled)
    {
        var connectionId = Context?.ConnectionId;

        try
        {
            await base.OnDisconnected(stopCalled).ConfigureAwait(false);
        }
        finally
        {
            _logger.LogDebug("A client is disconnected: {ConnectionId}", connectionId);

            if (!string.IsNullOrWhiteSpace(connectionId))
            {
                try
                {
                    await _onlineClientManager
                        .RemoveAsync(connectionId!)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Error while removing online client {ConnectionId}",
                        connectionId
                    );
                }
            }
        }
    }
}
