using System.Security.Claims;
using System.Security.Principal;
using Microsoft.AspNet.SignalR;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// Resolves SignalR user IDs from ABP's <see cref="AbpClaimTypes.UserId"/> (or <see cref="ClaimTypes.NameIdentifier"/>).
/// </summary>
public class AbpSignalRUserIdProvider : IUserIdProvider
{
    public virtual string? GetUserId(IRequest request)
    {
        Check.NotNull(request, nameof(request));

        if (request.User is ClaimsPrincipal claimsPrincipal)
        {
            return claimsPrincipal.FindFirst(AbpClaimTypes.UserId)?.Value
                   ?? claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                   ?? claimsPrincipal.Identity?.Name;
        }

        return request.User?.Identity?.Name;
    }
}
