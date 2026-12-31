using System;
using System.Security.Claims;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.Logging;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.RealTime;

public class OnlineClientInfoProvider : IOnlineClientInfoProvider
{
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IWebClientInfoProvider _webClientInfoProvider;
    private readonly ILogger<OnlineClientInfoProvider> _logger;

    public OnlineClientInfoProvider(
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IWebClientInfoProvider webClientInfoProvider,
        ILogger<OnlineClientInfoProvider> logger
    )
    {
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _webClientInfoProvider = webClientInfoProvider;
        _logger = logger;
    }

    public virtual IOnlineClient CreateClientForCurrentConnection(HubCallerContext context)
    {
        Check.NotNull(context, nameof(context));

        return new OnlineClient(
            context.ConnectionId,
            GetIpAddressOfClient(context),
            GetTenantId(context),
            GetUserId(context)
        );
    }

    protected virtual string GetIpAddressOfClient(HubCallerContext context)
    {
        try
        {
            return _webClientInfoProvider.ClientIpAddress ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Can not find IP address of client! connectionId: {ConnectionId}",
                context.ConnectionId
            );
            return string.Empty;
        }
    }

    protected virtual Guid? GetUserId(HubCallerContext context)
    {
        if (_currentUser.Id != null)
        {
            return _currentUser.Id;
        }

        var principal = context.User as ClaimsPrincipal;
        var claimValue =
            principal?.FindFirst(AbpClaimTypes.UserId)?.Value
            ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(claimValue, out var userId) ? userId : null;
    }

    protected virtual Guid? GetTenantId(HubCallerContext context)
    {
        if (_currentTenant.Id != null)
        {
            return _currentTenant.Id;
        }

        var environment = context.Request?.Environment;
        if (
            environment != null
            && environment.TryGetValue(
                AbpAspNetConsts.DefaultTenantIdResolveKey,
                out var tenantValue
            )
            && tenantValue != null
        )
        {
            if (tenantValue is Guid tenantGuid)
            {
                return tenantGuid;
            }

            if (Guid.TryParse(tenantValue.ToString(), out var parsedTenantId))
            {
                return parsedTenantId;
            }
        }

        return null;
    }
}
