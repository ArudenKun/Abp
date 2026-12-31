using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.RealTime;
using Volo.Abp.AspNet.RealTime.Notifications;

namespace Abp.AspNet.SampleApp.Controllers;

public class RealTimePageModel
{
    public IReadOnlyList<IOnlineClient> Clients { get; set; } = Array.Empty<IOnlineClient>();

    public int OnlineCount => Clients.Count;
}

public class RealTimeClientModel
{
    public string ConnectionId { get; set; } = string.Empty;

    public Guid? UserId { get; set; }

    public string IpAddress { get; set; } = string.Empty;

    public DateTime ConnectTime { get; set; }
}

public class RealTimeClientsModel
{
    public int Count { get; set; }

    public IReadOnlyList<RealTimeClientModel> Items { get; set; } =
        Array.Empty<RealTimeClientModel>();
}

[AbpMvcAuthorize(SampleAppPermissions.Books.Default)]
public class RealTimeController : AbpController
{
    private readonly IOnlineClientManager _onlineClientManager;
    private readonly IRealTimeNotifier _realTimeNotifier;

    public RealTimeController(
        IOnlineClientManager onlineClientManager,
        IRealTimeNotifier realTimeNotifier
    )
    {
        _onlineClientManager = onlineClientManager;
        _realTimeNotifier = realTimeNotifier;
    }

    [HttpGet]
    public virtual async Task<ActionResult> Index()
    {
        var clients = await _onlineClientManager.GetAllClientsAsync();

        return View(
            new RealTimePageModel
            {
                Clients = clients
                    .OrderBy(client => client.ConnectTime)
                    .ToList()
            }
        );
    }

    [HttpGet]
    public virtual async Task<ActionResult> Clients()
    {
        var clients = await _onlineClientManager.GetAllClientsAsync();
        var items = clients
            .OrderBy(client => client.ConnectTime)
            .Select(client => new RealTimeClientModel
            {
                ConnectionId = client.ConnectionId,
                UserId = client.UserId,
                IpAddress = client.IpAddress,
                ConnectTime = client.ConnectTime
            })
            .ToList();

        return AbpJson(
            new RealTimeClientsModel
            {
                Count = items.Count,
                Items = items
            },
            behavior: JsonRequestBehavior.AllowGet
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> SendTest(string? message)
    {
        if (CurrentUser.Id == null)
        {
            TempData["ErrorMessage"] = "You must be signed in to receive a real-time notification.";
            return RedirectToAction(nameof(Index));
        }

        var notification = new RealTimeNotification
        {
            TenantId = CurrentTenant.Id,
            UserId = CurrentUser.Id,
            NotificationName = "SampleMessage",
            Data = new
            {
                message = string.IsNullOrWhiteSpace(message)
                    ? "Hello from SampleApp real-time notifications!"
                    : message!.Trim(),
                userName = CurrentUser.UserName
            }
        };

        await _realTimeNotifier.SendNotificationsAsync(new[] { notification });

        TempData["SuccessMessage"] =
            "Real-time notification sent to your online connections. Open this page in another browser tab to see it live.";
        return RedirectToAction(nameof(Index));
    }
}
