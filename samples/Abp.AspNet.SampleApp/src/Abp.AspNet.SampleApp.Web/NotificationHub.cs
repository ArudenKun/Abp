using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;

namespace Abp.AspNet.SampleApp;

public class NotificationHub : Hub
{
    public Task SendMessage(string message)
    {
        return Clients.All.receiveMessage(message);
    }
}
