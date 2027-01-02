using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityUserRole : Entity, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid UserId { get; protected set; }

    public virtual Guid RoleId { get; protected set; }

    protected IdentityUserRole()
    {
    }

    public IdentityUserRole(Guid userId, Guid roleId, Guid? tenantId = null)
    {
        UserId = userId;
        RoleId = roleId;
        TenantId = tenantId;
    }

    public override object[] GetKeys()
    {
        return new object[] { UserId, RoleId };
    }
}
