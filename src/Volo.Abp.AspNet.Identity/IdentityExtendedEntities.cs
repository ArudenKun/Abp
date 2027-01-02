using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.SecurityLog;

namespace Volo.Abp.Identity;

public class IdentityClaimType : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual string Name { get; set; } = string.Empty;
    public virtual bool Required { get; set; }
    public virtual bool IsStatic { get; set; }
    public virtual string? Regex { get; set; }
    public virtual string? RegexDescription { get; set; }
    public virtual string? Description { get; set; }
    public virtual IdentityClaimValueType ValueType { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;

    protected IdentityClaimType()
    {
    }

    public IdentityClaimType(
        Guid id,
        string name,
        bool required,
        bool isStatic,
        string? regex,
        string? regexDescription,
        string? description,
        IdentityClaimValueType valueType
    )
        : base(id)
    {
        SetName(name);
        Required = required;
        IsStatic = isStatic;
        Regex = regex;
        RegexDescription = regexDescription;
        Description = description;
        ValueType = valueType;
        CreationTime = DateTime.Now;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            IdentityClaimTypeConsts.MaxNameLength
        );
    }
}

public class OrganizationUnit : Entity<Guid>, IMultiTenant, IHasConcurrencyStamp
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid? ParentId { get; set; }
    public virtual string Code { get; set; } = string.Empty;
    public virtual string DisplayName { get; set; } = string.Empty;
    public virtual int EntityVersion { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
    public virtual DateTime? LastModificationTime { get; set; }
    public virtual Guid? LastModifierId { get; set; }
    public virtual bool IsDeleted { get; set; }
    public virtual Guid? DeleterId { get; set; }
    public virtual DateTime? DeletionTime { get; set; }

    public virtual ICollection<OrganizationUnitRole> Roles { get; protected set; } =
        new List<OrganizationUnitRole>();

    protected OrganizationUnit()
    {
    }

    public OrganizationUnit(
        Guid id,
        string displayName,
        Guid? parentId = null,
        Guid? tenantId = null
    )
        : base(id)
    {
        SetDisplayName(displayName);
        ParentId = parentId;
        TenantId = tenantId;
        CreationTime = DateTime.Now;
    }

    public virtual void SetDisplayName(string displayName)
    {
        DisplayName = Check.NotNullOrWhiteSpace(
            displayName,
            nameof(displayName),
            OrganizationUnitConsts.MaxDisplayNameLength
        );
    }

    public virtual void SetParentId(Guid? parentId)
    {
        ParentId = parentId;
    }

    public virtual void SetCode(string code)
    {
        Code = Check.NotNullOrWhiteSpace(code, nameof(code), OrganizationUnitConsts.MaxCodeLength);
    }

    public virtual void AddRole(Guid roleId)
    {
        Check.NotDefaultOrNull<Guid>(roleId, nameof(roleId));
        if (!IsInRole(roleId))
        {
            Roles.Add(new OrganizationUnitRole(Id, roleId, TenantId));
        }
    }

    public virtual void RemoveRole(Guid roleId)
    {
        Check.NotDefaultOrNull<Guid>(roleId, nameof(roleId));
        var role = Roles.FirstOrDefault(x => x.RoleId == roleId);
        if (role != null)
        {
            Roles.Remove(role);
        }
    }

    public virtual bool IsInRole(Guid roleId)
    {
        Check.NotDefaultOrNull<Guid>(roleId, nameof(roleId));
        return Roles.Any(x => x.RoleId == roleId);
    }

    public static string CreateCode(params int[] numbers)
    {
        if (numbers == null || numbers.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(
            ".",
            numbers.Select(number =>
                number.ToString().PadLeft(OrganizationUnitConsts.CodeUnitLength, '0')
            )
        );
    }

    public static string AppendCode(string parentCode, string childCode)
    {
        if (string.IsNullOrEmpty(childCode))
        {
            return parentCode;
        }

        return string.IsNullOrEmpty(parentCode)
            ? childCode
            : parentCode + "." + childCode;
    }

    public static string GetParentCode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }

        var index = code!.LastIndexOf(".", StringComparison.Ordinal);
        return index <= 0 ? string.Empty : code.Substring(0, index);
    }

    public static string GetLastUnitCode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }

        var index = code!.LastIndexOf(".", StringComparison.Ordinal);
        return index < 0 ? code : code.Substring(index + 1);
    }

    public static string GetRelativeCode(string code, string parentCode)
    {
        if (string.IsNullOrEmpty(parentCode))
        {
            return code;
        }

        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }

        return code!.StartsWith(parentCode + ".", StringComparison.Ordinal)
            ? code.Substring(parentCode.Length + 1)
            : code;
    }

    public virtual string CalculateNextCode()
    {
        var lastUnitCode = GetLastUnitCode(Code);
        if (!int.TryParse(lastUnitCode, out var number))
        {
            number = 0;
        }

        var nextCode = CreateCode(number + 1);
        return AppendCode(GetParentCode(Code), nextCode);
    }
}

public class OrganizationUnitRole : Entity, IMultiTenant
{
    public virtual Guid RoleId { get; set; }
    public virtual Guid OrganizationUnitId { get; set; }
    public virtual Guid? TenantId { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }

    protected OrganizationUnitRole()
    {
    }

    public OrganizationUnitRole(Guid organizationUnitId, Guid roleId, Guid? tenantId = null)
    {
        OrganizationUnitId = organizationUnitId;
        RoleId = roleId;
        TenantId = tenantId;
        CreationTime = DateTime.Now;
    }

    public override object[] GetKeys() => new object[] { OrganizationUnitId, RoleId };
}

public class IdentityUserOrganizationUnit : Entity, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual Guid OrganizationUnitId { get; set; }
    public virtual Guid? TenantId { get; set; }
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }

    protected IdentityUserOrganizationUnit()
    {
    }

    public IdentityUserOrganizationUnit(Guid organizationUnitId, Guid userId, Guid? tenantId = null)
    {
        OrganizationUnitId = organizationUnitId;
        UserId = userId;
        TenantId = tenantId;
        CreationTime = DateTime.Now;
    }

    public override object[] GetKeys() => new object[] { OrganizationUnitId, UserId };
}

public class IdentitySecurityLog : Entity<Guid>, IMultiTenant, IHasConcurrencyStamp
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
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;

    protected IdentitySecurityLog()
    {
    }

    public IdentitySecurityLog(IGuidGenerator guidGenerator, SecurityLogInfo securityLogInfo)
        : base(guidGenerator.Create())
    {
        Check.NotNull(securityLogInfo, nameof(securityLogInfo));

        TenantId = securityLogInfo.TenantId;
        ApplicationName = securityLogInfo.ApplicationName;
        Identity = securityLogInfo.Identity;
        Action = securityLogInfo.Action;
        UserId = securityLogInfo.UserId;
        UserName = securityLogInfo.UserName;
        TenantName = securityLogInfo.TenantName;
        ClientId = securityLogInfo.ClientId;
        CorrelationId = securityLogInfo.CorrelationId;
        ClientIpAddress = securityLogInfo.ClientIpAddress;
        BrowserInfo = securityLogInfo.BrowserInfo;
        CreationTime = securityLogInfo.CreationTime;
        ExtraPropertiesJson =
            securityLogInfo.ExtraProperties == null || securityLogInfo.ExtraProperties.Count == 0
                ? "{}"
                : JsonConvert.SerializeObject(securityLogInfo.ExtraProperties);
    }
}

public class IdentityLinkUserInfo
{
    public Guid UserId { get; set; }
    public Guid? TenantId { get; set; }

    public IdentityLinkUserInfo(Guid userId, Guid? tenantId = null)
    {
        UserId = userId;
        TenantId = tenantId;
    }
}

public class IdentityLinkUser : Entity<Guid>
{
    public virtual Guid SourceUserId { get; set; }
    public virtual Guid? SourceTenantId { get; set; }
    public virtual Guid TargetUserId { get; set; }
    public virtual Guid? TargetTenantId { get; set; }

    protected IdentityLinkUser()
    {
    }

    public IdentityLinkUser(
        Guid id,
        Guid sourceUserId,
        Guid? sourceTenantId,
        Guid targetUserId,
        Guid? targetTenantId
    )
        : base(id)
    {
        SourceUserId = sourceUserId;
        SourceTenantId = sourceTenantId;
        TargetUserId = targetUserId;
        TargetTenantId = targetTenantId;
    }

    public IdentityLinkUser(
        Guid id,
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target
    )
        : this(id, source.UserId, source.TenantId, target.UserId, target.TenantId)
    {
    }
}

public class IdentityUserDelegation : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }
    public virtual Guid SourceUserId { get; set; }
    public virtual Guid TargetUserId { get; set; }
    public virtual DateTime StartTime { get; set; }
    public virtual DateTime EndTime { get; set; }

    protected IdentityUserDelegation()
    {
    }

    public IdentityUserDelegation(
        Guid id,
        Guid sourceUserId,
        Guid targetUserId,
        DateTime startTime,
        DateTime endTime,
        Guid? tenantId = null
    )
        : base(id)
    {
        SourceUserId = sourceUserId;
        TargetUserId = targetUserId;
        StartTime = startTime;
        EndTime = endTime;
        TenantId = tenantId;
    }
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

    protected IdentitySession()
    {
    }

    public IdentitySession(
        Guid id,
        string sessionId,
        string device,
        string? deviceInfo,
        Guid userId,
        Guid? tenantId,
        string? clientId,
        string? ipAddresses,
        DateTime signedIn,
        DateTime? lastAccessed = null
    )
        : base(id)
    {
        SessionId = Check.NotNullOrWhiteSpace(
            sessionId,
            nameof(sessionId),
            IdentitySessionConsts.MaxSessionIdLength
        );
        Device = Check.NotNullOrWhiteSpace(
            device,
            nameof(device),
            IdentitySessionConsts.MaxDeviceLength
        );
        DeviceInfo = deviceInfo;
        UserId = userId;
        TenantId = tenantId;
        ClientId = clientId;
        IpAddresses = ipAddresses;
        SignedIn = signedIn;
        LastAccessed = lastAccessed;
    }

    public virtual IEnumerable<string> GetIpAddresses()
    {
        if (string.IsNullOrWhiteSpace(IpAddresses))
        {
            return Array.Empty<string>();
        }

        return IpAddresses!
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(ip => ip.Trim())
            .Where(ip => !string.IsNullOrWhiteSpace(ip));
    }

    public virtual void SetIpAddresses(IEnumerable<string> ipAddresses)
    {
        var value = string.Join(",", (ipAddresses ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)));
        IpAddresses = value.Length > IdentitySessionConsts.MaxIpAddressesLength
            ? value.Substring(0, IdentitySessionConsts.MaxIpAddressesLength)
            : value;
    }

    public virtual void SetSignedInTime(DateTime signedIn)
    {
        SignedIn = signedIn;
    }

    public virtual void UpdateLastAccessedTime(DateTime? lastAccessed = null)
    {
        LastAccessed = lastAccessed ?? DateTime.Now;
    }
}

public class IdentityPasskeyData
{
    public byte[]? PublicKey { get; set; }
    public string? Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public uint SignCount { get; set; }
    public string[]? Transports { get; set; }
    public bool IsUserVerified { get; set; }
    public bool IsBackupEligible { get; set; }
    public bool IsBackedUp { get; set; }
    public byte[]? AttestationObject { get; set; }
    public byte[]? ClientDataJson { get; set; }
    public byte[]? Aaguid { get; set; }
}

public class IdentityUserPasskey : Entity, IMultiTenant
{
    public virtual byte[] CredentialId { get; set; } = Array.Empty<byte>();
    public virtual Guid? TenantId { get; set; }
    public virtual Guid UserId { get; set; }
    public virtual string? Data { get; set; }

    protected IdentityUserPasskey()
    {
    }

    public IdentityUserPasskey(
        Guid userId,
        byte[] credentialId,
        string? data = null,
        Guid? tenantId = null
    )
    {
        UserId = userId;
        CredentialId = Check.NotNull(credentialId, nameof(credentialId));
        Data = data;
        TenantId = tenantId;
    }

    public override object[] GetKeys() => new object[] { CredentialId };
}

public class IdentityUserPasswordHistory : Entity, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual string Password { get; set; } = string.Empty;
    public virtual Guid? TenantId { get; set; }
    public virtual DateTimeOffset CreatedAt { get; set; }

    protected IdentityUserPasswordHistory()
    {
    }

    public IdentityUserPasswordHistory(Guid userId, string password, Guid? tenantId = null)
    {
        UserId = userId;
        Password = Check.NotNullOrWhiteSpace(
            password,
            nameof(password),
            IdentityUserPasswordHistoriesConsts.MaxPasswordLength
        );
        TenantId = tenantId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public override object[] GetKeys() => new object[] { UserId, Password };
}

public class IdentityUserToken : Entity, IMultiTenant
{
    public virtual Guid UserId { get; set; }
    public virtual string LoginProvider { get; set; } = string.Empty;
    public virtual string Name { get; set; } = string.Empty;
    public virtual Guid? TenantId { get; set; }
    public virtual string? Value { get; set; }

    protected IdentityUserToken()
    {
    }

    public IdentityUserToken(
        Guid userId,
        string loginProvider,
        string name,
        string? value,
        Guid? tenantId = null
    )
    {
        UserId = userId;
        LoginProvider = Check.NotNullOrWhiteSpace(
            loginProvider,
            nameof(loginProvider),
            IdentityUserTokenConsts.MaxLoginProviderLength
        );
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            IdentityUserTokenConsts.MaxNameLength
        );
        Value = value;
        TenantId = tenantId;
    }

    public override object[] GetKeys() => new object[] { UserId, LoginProvider, Name };
}

public class IdentitySecurityLogContext
{
    public string? Identity { get; set; }
    public string? Action { get; set; }
    public string? UserName { get; set; }
    public string? ClientId { get; set; }
    public Dictionary<string, object?> ExtraProperties { get; } = new();

    public IdentitySecurityLogContext WithProperty(string key, object? value)
    {
        ExtraProperties[key] = value;
        return this;
    }
}
