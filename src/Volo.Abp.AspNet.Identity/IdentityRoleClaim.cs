using System;
using System.Security.Claims;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityRoleClaim : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RoleId { get; protected set; }

    public virtual string ClaimType { get; protected set; } = string.Empty;

    public virtual string ClaimValue { get; protected set; } = string.Empty;

    protected IdentityRoleClaim()
    {
    }

    public IdentityRoleClaim(Guid id, Guid roleId, Claim claim, Guid? tenantId = null)
        : base(id)
    {
        Check.NotNull(claim, nameof(claim));
        RoleId = roleId;
        ClaimType = claim.Type;
        ClaimValue = claim.Value;
        TenantId = tenantId;
    }
}
