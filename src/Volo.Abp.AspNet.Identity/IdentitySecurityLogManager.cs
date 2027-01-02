using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using Volo.Abp.SecurityLog;

namespace Volo.Abp.Identity;

public class IdentitySecurityLogManager : ITransientDependency
{
    protected ISecurityLogManager SecurityLogManager { get; }
    protected ICurrentPrincipalAccessor PrincipalAccessor { get; }

    public IdentitySecurityLogManager(
        ISecurityLogManager securityLogManager,
        ICurrentPrincipalAccessor principalAccessor
    )
    {
        SecurityLogManager = Check.NotNull(securityLogManager, nameof(securityLogManager));
        PrincipalAccessor = Check.NotNull(principalAccessor, nameof(principalAccessor));
    }

    public virtual async Task SaveAsync(IdentitySecurityLogContext context)
    {
        Check.NotNull(context, nameof(context));

        var userName = context.UserName;
        if (string.IsNullOrWhiteSpace(userName))
        {
            userName = PrincipalAccessor.Principal?.FindFirst(AbpClaimTypes.UserName)?.Value;
        }

        var identity = context.Identity;
        if (string.IsNullOrWhiteSpace(identity))
        {
            identity = userName;
        }

        await SecurityLogManager.SaveAsync(info =>
        {
            info.Action = context.Action;
            info.Identity = identity ?? string.Empty;
            info.UserName = userName;
            info.ClientId = context.ClientId;
            foreach (var item in context.ExtraProperties)
            {
                info.ExtraProperties[item.Key] = item.Value!;
            }
        });
    }

    public virtual Task SaveAsync(
        string action,
        string? identity = null,
        string? userName = null,
        string? clientId = null
    )
    {
        return SaveAsync(
            new IdentitySecurityLogContext
            {
                Action = action,
                Identity = identity,
                UserName = userName,
                ClientId = clientId
            }
        );
    }
}
