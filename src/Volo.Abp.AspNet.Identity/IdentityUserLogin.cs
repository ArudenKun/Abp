using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityUserLogin : Entity, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid UserId { get; protected set; }

    public virtual string LoginProvider { get; protected set; } = string.Empty;

    public virtual string ProviderKey { get; protected set; } = string.Empty;

    public virtual string ProviderDisplayName { get; protected set; } = string.Empty;

    protected IdentityUserLogin()
    {
    }

    public IdentityUserLogin(
        Guid userId,
        string loginProvider,
        string providerKey,
        string? providerDisplayName = null,
        Guid? tenantId = null
    )
    {
        Check.NotNullOrWhiteSpace(loginProvider, nameof(loginProvider));
        Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey));

        UserId = userId;
        LoginProvider = loginProvider;
        ProviderKey = providerKey;
        ProviderDisplayName = providerDisplayName ?? loginProvider;
        TenantId = tenantId;
    }

    public override object[] GetKeys()
    {
        return new object[] { UserId, LoginProvider, ProviderKey };
    }
}
