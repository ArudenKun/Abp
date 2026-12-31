using System;

namespace Volo.Abp.AspNet.RealTime;

public interface IUserIdentifier
{
    Guid? TenantId { get; }

    Guid? UserId { get; }
}

public class UserIdentifier : IUserIdentifier
{
    public Guid? TenantId { get; }

    public Guid? UserId { get; }

    public UserIdentifier(Guid? tenantId, Guid? userId)
    {
        TenantId = tenantId;
        UserId = userId;
    }
}
