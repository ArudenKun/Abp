using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNet.Identity;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityRole : CreationAuditedAggregateRoot<Guid>, IRole<Guid>, IMultiTenant
{
    private string? _extraPropertiesJson;

    /// <summary>
    /// EF6 storage column for <see cref="Volo.Abp.Data.IHasExtraProperties.ExtraProperties"/>.
    /// </summary>
    public virtual string? ExtraPropertiesJson
    {
        get => _extraPropertiesJson;
        set
        {
            if (string.Equals(_extraPropertiesJson, value, StringComparison.Ordinal))
            {
                return;
            }

            _extraPropertiesJson = value;
            this.LoadExtraPropertiesFromJson(value);
        }
    }

    public virtual Guid? TenantId { get; protected set; }

    public virtual string Name { get; set; } = string.Empty;

    public virtual string NormalizedName { get; protected internal set; } = string.Empty;

    public virtual bool IsDefault { get; set; }

    public virtual bool IsStatic { get; set; }

    public virtual bool IsPublic { get; set; }

    public virtual int EntityVersion { get; set; }

    public virtual ICollection<IdentityRoleClaim> Claims { get; protected set; }

    protected IdentityRole()
    {
        Claims = new Collection<IdentityRoleClaim>();
    }

    public IdentityRole(Guid id, string name, Guid? tenantId = null)
        : base(id)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));

        TenantId = tenantId;
        Name = name;
        NormalizedName = IdentityUser.Normalize(name);
        Claims = new Collection<IdentityRoleClaim>();
    }

    public virtual void ChangeName(string name)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));
        Name = name;
        NormalizedName = IdentityUser.Normalize(name);
    }

    public virtual void AddClaim(Guid id, Claim claim)
    {
        Check.NotNull(claim, nameof(claim));
        Claims.Add(new IdentityRoleClaim(id, Id, claim, TenantId));
    }

    public virtual void RemoveClaim(Claim claim)
    {
        Check.NotNull(claim, nameof(claim));
        foreach (var item in new List<IdentityRoleClaim>(Claims))
        {
            if (item.ClaimType == claim.Type && item.ClaimValue == claim.Value)
            {
                Claims.Remove(item);
            }
        }
    }
}
