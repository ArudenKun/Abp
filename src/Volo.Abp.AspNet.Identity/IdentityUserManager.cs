using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.Identity;

public class IdentityUserManager : UserManager<IdentityUser, Guid>
{
    private readonly IdentityUserStore _store;
    private readonly IDistributedCache<AbpDynamicClaimCacheItem> _dynamicClaimCache;

    public AbpIdentityOptions Options { get; }

    public IdentityUserManager(
        IdentityUserStore store,
        IOptions<AbpIdentityOptions> options,
        IDistributedCache<AbpDynamicClaimCacheItem> dynamicClaimCache
    )
        : base(store)
    {
        _store = store;
        _dynamicClaimCache = dynamicClaimCache;
        Options = options.Value;

        UserLockoutEnabledByDefault = Options.UserLockoutEnabledByDefault;
        DefaultAccountLockoutTimeSpan = Options.DefaultAccountLockoutTimeSpan;
        MaxFailedAccessAttemptsBeforeLockout = Options.MaxFailedAccessAttemptsBeforeLockout;
    }

    public virtual async Task<IdentityUser> GetByIdAsync(Guid id)
    {
        var user = await FindByIdAsync(id);
        if (user == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), id);
        }

        return user;
    }

    public virtual Task<IdentityUser?> FindByNameOrEmailAsync(string userNameOrEmailAddress)
    {
        return _store.FindByNameOrEmailAsync(userNameOrEmailAddress);
    }

    public virtual Task<IdentityUser?> FindByLoginAsync(string loginProvider, string providerKey)
    {
        return _store.FindByLoginAsync(loginProvider, providerKey);
    }

    public virtual Task<IdentityResult> AddLoginAsync(IdentityUser user, UserLoginInfo login)
    {
        Check.NotNull(user, nameof(user));
        return base.AddLoginAsync(user.Id, login);
    }

    public virtual Task<IdentityResult> RemoveLoginAsync(IdentityUser user, UserLoginInfo login)
    {
        Check.NotNull(user, nameof(user));
        return base.RemoveLoginAsync(user.Id, login);
    }

    public virtual Task<IList<UserLoginInfo>> GetLoginsAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return base.GetLoginsAsync(user.Id);
    }

    public override async Task<IdentityResult> CreateAsync(IdentityUser user)
    {
        user.SetNormalizedNames();

        var duplicateResult = await CheckDuplicateUsernameOrEmailAddressAsync(
            user.Id,
            user.UserName,
            user.Email
        );
        if (!duplicateResult.Succeeded)
        {
            return duplicateResult;
        }

        return await base.CreateAsync(user);
    }

    public override async Task<IdentityResult> UpdateAsync(IdentityUser user)
    {
        user.SetNormalizedNames();

        var duplicateResult = await CheckDuplicateUsernameOrEmailAddressAsync(
            user.Id,
            user.UserName,
            user.Email
        );
        if (!duplicateResult.Succeeded)
        {
            return duplicateResult;
        }

        var originalUserName = await _store.FindOriginalUserNameAsync(user.Id);
        if (string.Equals(originalUserName, Options.AdminUserName, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(user.UserName, Options.AdminUserName, StringComparison.OrdinalIgnoreCase))
        {
            return IdentityResult.Failed($"Can not rename the admin user '{Options.AdminUserName}'.");
        }

        var result = await base.UpdateAsync(user);
        if (result.Succeeded)
        {
            await _dynamicClaimCache.RemoveAsync(
                AbpDynamicClaimCacheItem.CalculateCacheKey(user.Id, user.TenantId)
            );
        }

        return result;
    }

    public override async Task<IdentityResult> DeleteAsync(IdentityUser user)
    {
        var originalUserName = await _store.FindOriginalUserNameAsync(user.Id);
        if (string.Equals(originalUserName, Options.AdminUserName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.UserName, Options.AdminUserName, StringComparison.OrdinalIgnoreCase))
        {
            return IdentityResult.Failed($"Can not delete the admin user '{Options.AdminUserName}'.");
        }

        var result = await base.DeleteAsync(user);
        if (result.Succeeded)
        {
            await _dynamicClaimCache.RemoveAsync(
                AbpDynamicClaimCacheItem.CalculateCacheKey(user.Id, user.TenantId)
            );
        }

        return result;
    }

    public virtual async Task<IdentityResult> CheckDuplicateUsernameOrEmailAddressAsync(
        Guid? expectedUserId,
        string userName,
        string email
    )
    {
        var user = await FindByNameAsync(userName);
        if (user != null && user.Id != expectedUserId)
        {
            return IdentityResult.Failed($"User name '{userName}' is already taken.");
        }

        user = await FindByEmailAsync(email);
        if (user != null && user.Id != expectedUserId)
        {
            return IdentityResult.Failed($"Email '{email}' is already taken.");
        }

        return IdentityResult.Success;
    }

    public virtual Task<IdentityResult> SetUserNameAsync(IdentityUser user, string userName)
    {
        Check.NotNull(user, nameof(user));
        user.UserName = userName;
        user.SetNormalizedNames();
        return UpdateAsync(user);
    }

    public virtual async Task<IdentityResult> SetEmailAsync(IdentityUser user, string email)
    {
        Check.NotNull(user, nameof(user));
        user.Email = email;
        user.NormalizedEmail = IdentityUser.Normalize(email);
        user.EmailConfirmed = false;
        var result = await UpdateAsync(user);
        if (result.Succeeded)
        {
            await UpdateSecurityStampAsync(user.Id);
        }

        return result;
    }

    public virtual Task<IdentityResult> SetEmailConfirmedAsync(IdentityUser user, bool confirmed)
    {
        Check.NotNull(user, nameof(user));
        user.EmailConfirmed = confirmed;
        return UpdateAsync(user);
    }

    public virtual Task<IdentityResult> SetPhoneNumberAsync(IdentityUser user, string phoneNumber)
    {
        Check.NotNull(user, nameof(user));
        user.PhoneNumber = phoneNumber ?? string.Empty;
        user.PhoneNumberConfirmed = false;
        return UpdateAsync(user);
    }

    public virtual Task<IdentityResult> SetLockoutEnabledAsync(IdentityUser user, bool enabled)
    {
        Check.NotNull(user, nameof(user));
        user.LockoutEnabled = enabled;
        return UpdateAsync(user);
    }

    public virtual async Task<IdentityResult> SetRolesAsync(
        IdentityUser user,
        IEnumerable<string> roleNames
    )
    {
        var newRoleNames = roleNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var currentRoleNames = await GetRolesAsync(user.Id);
        var changed = false;

        foreach (var roleName in currentRoleNames)
        {
            if (!newRoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase))
            {
                var result = await RemoveFromRoleAsync(user.Id, roleName);
                if (!result.Succeeded)
                {
                    return result;
                }

                changed = true;
            }
        }

        foreach (var roleName in newRoleNames)
        {
            if (!currentRoleNames.Contains(roleName, StringComparer.OrdinalIgnoreCase))
            {
                var result = await AddToRoleAsync(user.Id, roleName);
                if (!result.Succeeded)
                {
                    return result;
                }

                changed = true;
            }
        }

        if (changed)
        {
            await UpdateSecurityStampAsync(user.Id);
        }

        return IdentityResult.Success;
    }

    public virtual async Task<IdentityResult> ChangePasswordAsync(
        IdentityUser user,
        string newPassword
    )
    {
        var validationResult = await PasswordValidator.ValidateAsync(newPassword);
        if (!validationResult.Succeeded)
        {
            return validationResult;
        }

        await _store.SetPasswordHashAsync(user, PasswordHasher.HashPassword(newPassword));
        await UpdateSecurityStampAsync(user.Id);
        return IdentityResult.Success;
    }

    public override async Task<ClaimsIdentity> CreateIdentityAsync(
        IdentityUser user,
        string authenticationType
    )
    {
        var identity = await base.CreateIdentityAsync(user, authenticationType);

        if (!identity.HasClaim(c => c.Type == AbpClaimTypes.UserId))
        {
            identity.AddClaim(new Claim(AbpClaimTypes.UserId, user.Id.ToString()));
        }

        if (!identity.HasClaim(c => c.Type == AbpClaimTypes.UserName))
        {
            identity.AddClaim(new Claim(AbpClaimTypes.UserName, user.UserName));
        }

        if (!string.IsNullOrWhiteSpace(user.Email) &&
            !identity.HasClaim(c => c.Type == AbpClaimTypes.Email))
        {
            identity.AddClaim(new Claim(AbpClaimTypes.Email, user.Email));
        }

        if (!identity.HasClaim(c => c.Type == ClaimTypes.Name))
        {
            identity.AddClaim(new Claim(ClaimTypes.Name, user.UserName));
        }

        var roleClaimType = identity.RoleClaimType;
        if (!string.Equals(roleClaimType, AbpClaimTypes.Role, StringComparison.Ordinal))
        {
            var existingRoleClaims = identity.FindAll(roleClaimType).ToList();
            foreach (var roleClaim in existingRoleClaims)
            {
                if (!identity.HasClaim(AbpClaimTypes.Role, roleClaim.Value))
                {
                    identity.AddClaim(new Claim(AbpClaimTypes.Role, roleClaim.Value));
                }
            }
        }

        return identity;
    }
}
