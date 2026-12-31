using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.PermissionManagement;

public class PermissionGrant : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual string ProviderName { get; protected set; } = string.Empty;

    public virtual string ProviderKey { get; protected set; } = string.Empty;

    protected PermissionGrant()
    {
    }

    public PermissionGrant(
        Guid id,
        string name,
        string providerName,
        string providerKey,
        Guid? tenantId = null
    )
        : base(id)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));
        Check.NotNullOrWhiteSpace(providerName, nameof(providerName));
        Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey));

        Name = name;
        ProviderName = providerName;
        ProviderKey = providerKey;
        TenantId = tenantId;
    }

    public virtual void UpdateProviderKey(string providerKey)
    {
        Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey));
        ProviderKey = providerKey;
    }
}
