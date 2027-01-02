using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Claims;
using Microsoft.AspNet.Identity;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityUser : FullAuditedAggregateRoot<Guid>, Volo.Abp.Users.IUser, IUser<Guid>, IMultiTenant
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

    public virtual string UserName { get; set; } = string.Empty;

    public virtual string NormalizedUserName { get; protected internal set; } = string.Empty;

    public virtual string Name { get; set; } = string.Empty;

    public virtual string Surname { get; set; } = string.Empty;

    public virtual string Email { get; protected internal set; } = string.Empty;

    public virtual string NormalizedEmail { get; protected internal set; } = string.Empty;

    public virtual bool EmailConfirmed { get; protected internal set; }

    public virtual string PasswordHash { get; protected internal set; } = string.Empty;

    public virtual string SecurityStamp { get; protected internal set; } = string.Empty;

    public virtual bool IsExternal { get; set; }

    public virtual string PhoneNumber { get; protected internal set; } = string.Empty;

    public virtual bool PhoneNumberConfirmed { get; protected internal set; }

    public virtual bool IsActive { get; protected internal set; }

    public virtual bool TwoFactorEnabled { get; protected internal set; }

    public virtual DateTimeOffset? LockoutEnd { get; protected internal set; }

    public virtual bool LockoutEnabled { get; protected internal set; }

    public virtual int AccessFailedCount { get; protected internal set; }

    public virtual int EntityVersion { get; set; }

    public virtual bool Leaved { get; set; }

    public virtual bool ShouldChangePasswordOnNextLogin { get; protected internal set; }

    public virtual DateTimeOffset? LastPasswordChangeTime { get; protected internal set; }

    public virtual DateTimeOffset? LastSignInTime { get; protected internal set; }

    public virtual ICollection<IdentityUserRole> Roles { get; protected set; }

    public virtual ICollection<IdentityUserClaim> Claims { get; protected set; }

    public virtual ICollection<IdentityUserLogin> Logins { get; protected set; }

    public virtual ICollection<IdentityUserOrganizationUnit> OrganizationUnits { get; protected set; }

    public virtual ICollection<IdentityUserPasskey> Passkeys { get; protected set; }

    public virtual ICollection<IdentityUserPasswordHistory> PasswordHistories { get; protected set; }

    public virtual ICollection<IdentityUserToken> Tokens { get; protected set; }

    protected IdentityUser()
    {
        Roles = new Collection<IdentityUserRole>();
        Claims = new Collection<IdentityUserClaim>();
        Logins = new Collection<IdentityUserLogin>();
        OrganizationUnits = new Collection<IdentityUserOrganizationUnit>();
        Passkeys = new Collection<IdentityUserPasskey>();
        PasswordHistories = new Collection<IdentityUserPasswordHistory>();
        Tokens = new Collection<IdentityUserToken>();
    }

    public IdentityUser(Guid id, string userName, string email, Guid? tenantId = null)
        : base(id)
    {
        Check.NotNullOrWhiteSpace(userName, nameof(userName));
        Check.NotNullOrWhiteSpace(email, nameof(email));

        TenantId = tenantId;
        UserName = userName;
        NormalizedUserName = Normalize(userName);
        Email = email;
        NormalizedEmail = Normalize(email);
        SecurityStamp = Guid.NewGuid().ToString();
        IsActive = true;
        Roles = new Collection<IdentityUserRole>();
        Claims = new Collection<IdentityUserClaim>();
        Logins = new Collection<IdentityUserLogin>();
        OrganizationUnits = new Collection<IdentityUserOrganizationUnit>();
        Passkeys = new Collection<IdentityUserPasskey>();
        PasswordHistories = new Collection<IdentityUserPasswordHistory>();
        Tokens = new Collection<IdentityUserToken>();
    }

    public virtual void AddRole(Guid roleId)
    {
        Check.NotNull(roleId, nameof(roleId));
        if (!IsInRole(roleId))
        {
            Roles.Add(new IdentityUserRole(Id, roleId, TenantId));
        }
    }

    public virtual void RemoveRole(Guid roleId)
    {
        Check.NotNull(roleId, nameof(roleId));
        if (IsInRole(roleId))
        {
            var item = FindRole(roleId);
            if (item != null)
            {
                Roles.Remove(item);
            }
        }
    }

    public virtual bool IsInRole(Guid roleId)
    {
        Check.NotNull(roleId, nameof(roleId));
        return FindRole(roleId) != null;
    }

    public virtual void AddClaim(Guid id, Claim claim)
    {
        Check.NotNull(claim, nameof(claim));
        Claims.Add(new IdentityUserClaim(id, Id, claim, TenantId));
    }

    public virtual void AddClaims(Func<Guid> idGenerator, IEnumerable<Claim> claims)
    {
        Check.NotNull(idGenerator, nameof(idGenerator));
        Check.NotNull(claims, nameof(claims));
        foreach (var claim in claims)
        {
            AddClaim(idGenerator(), claim);
        }
    }

    public virtual void RemoveClaim(Claim claim)
    {
        Check.NotNull(claim, nameof(claim));
        foreach (var item in new List<IdentityUserClaim>(Claims))
        {
            if (item.ClaimType == claim.Type && item.ClaimValue == claim.Value)
            {
                Claims.Remove(item);
            }
        }
    }

    public virtual void AddLogin(UserLoginInfo login)
    {
        Check.NotNull(login, nameof(login));
        if (FindLogin(login.LoginProvider, login.ProviderKey) != null)
        {
            return;
        }

        Logins.Add(
            new IdentityUserLogin(
                Id,
                login.LoginProvider,
                login.ProviderKey,
                login.LoginProvider,
                TenantId
            )
        );
    }

    public virtual void RemoveLogin(string loginProvider, string providerKey)
    {
        var login = FindLogin(loginProvider, providerKey);
        if (login != null)
        {
            Logins.Remove(login);
        }
    }

    public virtual IdentityUserLogin? FindLogin(string loginProvider, string providerKey)
    {
        foreach (var login in Logins)
        {
            if (string.Equals(login.LoginProvider, loginProvider, StringComparison.Ordinal) &&
                string.Equals(login.ProviderKey, providerKey, StringComparison.Ordinal))
            {
                return login;
            }
        }

        return null;
    }

    public virtual void SetIsActive(bool isActive)
    {
        IsActive = isActive;
    }

    public virtual void SetNormalizedNames()
    {
        NormalizedUserName = Normalize(UserName);
        NormalizedEmail = Normalize(Email);
    }

    public static string Normalize(string value)
    {
        return value == null ? string.Empty : value.ToUpperInvariant();
    }

    private IdentityUserRole? FindRole(Guid roleId)
    {
        foreach (var role in Roles)
        {
            if (role.RoleId == roleId)
            {
                return role;
            }
        }

        return null;
    }
}
