using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityClaimType : Entity<Guid>
{
    public virtual string Name { get; set; } = string.Empty;
    public virtual bool Required { get; set; }
    public virtual bool IsStatic { get; set; }
    public virtual string? Regex { get; set; }
    public virtual string? RegexDescription { get; set; }
    public virtual string? Description { get; set; }
    public virtual int ValueType { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; }
    public virtual string? ConcurrencyStamp { get; set; }
}

public class OrganizationUnit : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid? ParentId { get; set; }
    public virtual string Code { get; set; } = string.Empty;
    public virtual string DisplayName { get; set; } = string.Empty;
    public virtual int EntityVersion { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; }
    public virtual string? ConcurrencyStamp { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
    public virtual DateTime? LastModificationTime { get; set; }
    public virtual Guid? LastModifierId { get; set; }
    public virtual bool IsDeleted { get; set; }
    public virtual Guid? DeleterId { get; set; }
    public virtual DateTime? DeletionTime { get; set; }
}

public class OrganizationUnitRole : Entity<Guid>, IMultiTenant
{
    public virtual Guid RoleId { get; set; }
    public virtual Guid OrganizationUnitId { get; set; }
    public virtual Guid? TenantId { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
}

public class IdentityUserOrganizationUnit : Entity<Guid>, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual Guid OrganizationUnitId { get; set; }
    public virtual Guid? TenantId { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
}

public class IdentitySecurityLog : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual string? ApplicationName { get; set; }
    public virtual string? Identity { get; set; }
    public virtual string? Action { get; set; }
    public virtual Guid? UserId { get; set; }
    public virtual string? UserName { get; set; }
    public virtual string? TenantName { get; set; }
    public virtual string? ClientId { get; set; }
    public virtual string? CorrelationId { get; set; }
    public virtual string? ClientIpAddress { get; set; }
    public virtual string? BrowserInfo { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; }
    public virtual string? ConcurrencyStamp { get; set; }
}

public class IdentityLinkUser : Entity<Guid>
{
    public virtual Guid SourceUserId { get; set; }
    public virtual Guid? SourceTenantId { get; set; }
    public virtual Guid TargetUserId { get; set; }
    public virtual Guid? TargetTenantId { get; set; }
}

public class IdentityUserDelegation : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid SourceUserId { get; set; }
    public virtual Guid TargetUserId { get; set; }
    public virtual DateTime StartTime { get; set; }
    public virtual DateTime EndTime { get; set; }
}

public class IdentitySession : Entity<Guid>, IMultiTenant
{
    public virtual string SessionId { get; set; } = string.Empty;
    public virtual string Device { get; set; } = string.Empty;
    public virtual string? DeviceInfo { get; set; }
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string? ClientId { get; set; }
    public virtual string? IpAddresses { get; set; }
    public virtual DateTime SignedIn { get; set; }
    public virtual DateTime? LastAccessed { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; }
}

public class IdentityUserPasskey : Entity<Guid>, IMultiTenant
{
    public virtual byte[] CredentialId { get; set; } = Array.Empty<byte>();
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string? Data { get; set; }
}

public class IdentityUserPasswordHistory : Entity<Guid>, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual string Password { get; set; } = string.Empty;
    public virtual Guid? TenantId { get; set; }
    public virtual DateTimeOffset CreatedAt { get; set; }
}

public class IdentityUserToken : Entity<Guid>, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual string LoginProvider { get; set; } = string.Empty;
    public virtual string Name { get; set; } = string.Empty;
    public virtual Guid? TenantId { get; set; }
    public virtual string? Value { get; set; }
}
