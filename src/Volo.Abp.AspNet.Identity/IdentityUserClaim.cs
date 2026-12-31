using System;
using System.Security.Claims;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityUserClaim : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid UserId { get; protected set; }

    public virtual string ClaimType { get; protected set; } = string.Empty;

    public virtual string ClaimValue { get; protected set; } = string.Empty;

    protected IdentityUserClaim()
    {
    }

    public IdentityUserClaim(Guid id, Guid userId, Claim claim, Guid? tenantId = null)
        : base(id)
    {
        Check.NotNull(claim, nameof(claim));
        UserId = userId;
        ClaimType = claim.Type;
        ClaimValue = claim.Value;
        TenantId = tenantId;
    }
}
