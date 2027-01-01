using System;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.PermissionManagement;

public class ResourcePermissionGrant : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    [NotNull]
    public virtual string Name { get; protected set; } = string.Empty;

    [NotNull]
    public virtual string ProviderName { get; protected set; } = string.Empty;

    [NotNull]
    public virtual string ProviderKey { get; protected internal set; } = string.Empty;

    [NotNull]
    public virtual string ResourceName { get; protected set; } = string.Empty;

    [NotNull]
    public virtual string ResourceKey { get; protected set; } = string.Empty;

    protected ResourcePermissionGrant()
    {
    }

    public ResourcePermissionGrant(
        Guid id,
        [NotNull] string name,
        [NotNull] string resourceName,
        [NotNull] string resourceKey,
        [NotNull] string providerName,
        [CanBeNull] string providerKey,
        Guid? tenantId = null)
        : base(id)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));

        Name = name;
        ResourceName = Check.NotNullOrWhiteSpace(resourceName, nameof(resourceName));
        ResourceKey = Check.NotNullOrWhiteSpace(resourceKey, nameof(resourceKey));
        ProviderName = Check.NotNullOrWhiteSpace(providerName, nameof(providerName));
        ProviderKey = Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey));
        TenantId = tenantId;
    }
}
