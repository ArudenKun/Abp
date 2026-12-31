using System.Threading.Tasks;
using Volo.Abp.AspNet.RealTime.Hubs;

namespace Abp.AspNet.SampleApp;

public class NotificationHub : AbpHubBase
{
    public Task SendMessage(string message)
    {
        return Clients.All.receiveMessage(message);
    }
}
