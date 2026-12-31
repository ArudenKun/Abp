using Microsoft.AspNet.SignalR.Hubs;

namespace Volo.Abp.AspNet.RealTime;

public interface IOnlineClientInfoProvider
{
    IOnlineClient CreateClientForCurrentConnection(HubCallerContext context);
}
