using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserManager : UserManager<IdentityUser, Guid>
{
    private readonly IdentityUserStore _store;
    private readonly IDistributedCache<AbpDynamicClaimCacheItem> _dynamicClaimCache;
    private readonly IOrganizationUnitRepository? _organizationUnitRepository;
    private readonly IRepository<IdentityUserOrganizationUnit>? _userOrganizationUnitRepository;
    private readonly IUnitOfWorkManager? _unitOfWorkManager;
    private readonly ICurrentTenant? _currentTenant;

    public AbpIdentityOptions Options { get; }

    public IdentityUserManager(
        IdentityUserStore store,
        IOptions<AbpIdentityOptions> options,
        IDistributedCache<AbpDynamicClaimCacheItem> dynamicClaimCache,
        IOrganizationUnitRepository? organizationUnitRepository = null,
        IRepository<IdentityUserOrganizationUnit>? userOrganizationUnitRepository = null,
        IUnitOfWorkManager? unitOfWorkManager = null,
        ICurrentTenant? currentTenant = null
    )
        : base(store)
    {
        _store = store;
        _dynamicClaimCache = dynamicClaimCache;
        _organizationUnitRepository = organizationUnitRepository;
        _userOrganizationUnitRepository = userOrganizationUnitRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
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

    public virtual Task<string?> GetTokenAsync(
        IdentityUser user,
        string loginProvider,
        string name
    )
    {
        return _store.GetTokenAsync(user, loginProvider, name);
    }

    public virtual Task SetTokenAsync(
        IdentityUser user,
        string loginProvider,
        string name,
        string? value
    )
    {
        return _store.SetTokenAsync(user, loginProvider, name, value);
    }

    public virtual Task RemoveTokenAsync(IdentityUser user, string loginProvider, string name)
    {
        return _store.RemoveTokenAsync(user, loginProvider, name);
    }

    public virtual Task<List<IdentityUserToken>> GetTokensAsync(IdentityUser user)
    {
        return _store.GetTokensAsync(user);
    }

    public virtual Task<List<IdentityUserPasskey>> GetPasskeysAsync(IdentityUser user)
    {
        return _store.GetPasskeysAsync(user);
    }

    public virtual Task<IdentityUserPasskey?> FindPasskeyAsync(
        IdentityUser user,
        byte[] credentialId
    )
    {
        return _store.FindPasskeyAsync(user, credentialId);
    }

    public virtual Task<IdentityUser?> FindByPasskeyIdAsync(byte[] credentialId)
    {
        return _store.FindByPasskeyIdAsync(credentialId);
    }

    public virtual Task AddOrUpdatePasskeyAsync(
        IdentityUser user,
        byte[] credentialId,
        IdentityPasskeyData data
    )
    {
        return _store.AddOrUpdatePasskeyAsync(user, credentialId, data);
    }

    public virtual Task RemovePasskeyAsync(IdentityUser user, byte[] credentialId)
    {
        return _store.RemovePasskeyAsync(user, credentialId);
    }

    public virtual Task<List<IdentityUserPasswordHistory>> GetPasswordHistoriesAsync(
        IdentityUser user
    )
    {
        return _store.GetPasswordHistoriesAsync(user);
    }

    public virtual Task AddToOrganizationUnitAsync(Guid userId, Guid organizationUnitId)
    {
        return AddToOrganizationUnitAsync(userId, organizationUnitId, null);
    }

    protected virtual async Task AddToOrganizationUnitAsync(
        Guid userId,
        Guid organizationUnitId,
        Guid? tenantId
    )
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Check.NotDefaultOrNull<Guid>(organizationUnitId, nameof(organizationUnitId));
        EnsureOrganizationUnitDependencies();

        var user = await FindByIdAsync(userId);
        if (user == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), userId);
        }

        var organizationUnit = await _organizationUnitRepository!.GetAsync(organizationUnitId);
        await AddToOrganizationUnitAsync(user, organizationUnit);
    }

    public virtual async Task AddToOrganizationUnitAsync(
        IdentityUser user,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        EnsureOrganizationUnitDependencies();
        var uowManager = _unitOfWorkManager!;

        await uowManager.WithUnitOfWorkAsync(async () =>
        {
            var existing = await _userOrganizationUnitRepository!.FirstOrDefaultAsync(x =>
                x.UserId == user.Id && x.OrganizationUnitId == organizationUnit.Id
            );
            if (existing == null)
            {
                await _userOrganizationUnitRepository!.InsertAsync(
                    new IdentityUserOrganizationUnit(
                        organizationUnit.Id,
                        user.Id,
                        user.TenantId ?? organizationUnit.TenantId ?? _currentTenant?.Id
                    )
                );
                await uowManager.Current!.SaveChangesAsync();
                await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
            }
        });
    }

    public virtual Task RemoveFromOrganizationUnitAsync(Guid userId, Guid organizationUnitId)
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Check.NotDefaultOrNull<Guid>(organizationUnitId, nameof(organizationUnitId));
        EnsureOrganizationUnitDependencies();
        var uowManager = _unitOfWorkManager!;

        return uowManager.WithUnitOfWorkAsync(async () =>
        {
            await _userOrganizationUnitRepository!.DeleteAsync(x =>
                x.UserId == userId && x.OrganizationUnitId == organizationUnitId
            );
            await uowManager.Current!.SaveChangesAsync();
            await RemoveDynamicClaimCacheAsync(userId, _currentTenant?.Id);
        });
    }

    public virtual Task RemoveFromOrganizationUnitAsync(
        IdentityUser user,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        return RemoveFromOrganizationUnitAsync(user.Id, organizationUnit.Id);
    }

    public virtual Task SetOrganizationUnitsAsync(Guid userId, Guid[] organizationUnitIds)
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        EnsureOrganizationUnitDependencies();
        var uowManager = _unitOfWorkManager!;

        return uowManager.WithUnitOfWorkAsync(async () =>
        {
            var user = await FindByIdAsync(userId);
            if (user == null)
            {
                throw new EntityNotFoundException(typeof(IdentityUser), userId);
            }

            var targetIds = (organizationUnitIds ?? Array.Empty<Guid>()).Distinct().ToArray();
            var current = await _userOrganizationUnitRepository!.GetListAsync(x =>
                x.UserId == userId
            );
            var currentIds = current.Select(x => x.OrganizationUnitId).ToList();

            foreach (var item in current.Where(x => !targetIds.Contains(x.OrganizationUnitId)))
            {
                await _userOrganizationUnitRepository!.DeleteAsync(item);
            }

            foreach (var organizationUnitId in targetIds.Where(x => !currentIds.Contains(x)))
            {
                var organizationUnit = await _organizationUnitRepository!.GetAsync(
                    organizationUnitId
                );
                await _userOrganizationUnitRepository!.InsertAsync(
                    new IdentityUserOrganizationUnit(
                        organizationUnitId,
                        userId,
                        user.TenantId ?? organizationUnit.TenantId ?? _currentTenant?.Id
                    )
                );
            }

            await uowManager.Current!.SaveChangesAsync();
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual Task SetOrganizationUnitsAsync(
        IdentityUser user,
        Guid[] organizationUnitIds
    )
    {
        Check.NotNull(user, nameof(user));
        return SetOrganizationUnitsAsync(user.Id, organizationUnitIds);
    }

    public virtual async Task<List<OrganizationUnit>> GetOrganizationUnitsAsync(
        IdentityUser user,
        bool includeDetails = false
    )
    {
        Check.NotNull(user, nameof(user));
        EnsureOrganizationUnitDependencies();

        return await _unitOfWorkManager!.WithUnitOfWorkAsync(async () =>
        {
            var memberships = await _userOrganizationUnitRepository!.GetListAsync(x =>
                x.UserId == user.Id
            );
            return await _organizationUnitRepository!.GetListAsync(
                memberships.Select(x => x.OrganizationUnitId),
                includeDetails
            );
        });
    }

    public virtual async Task<List<IdentityUser>> GetUsersInOrganizationUnitAsync(
        OrganizationUnit organizationUnit,
        bool includeDetails = false
    )
    {
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        EnsureOrganizationUnitDependencies();
        return await _organizationUnitRepository!.GetMembersAsync(
            organizationUnit,
            includeDetails: includeDetails
        );
    }

    public virtual async Task<bool> IsInOrganizationUnitAsync(
        Guid userId,
        Guid organizationUnitId
    )
    {
        EnsureOrganizationUnitDependencies();
        var membership = await _userOrganizationUnitRepository!.FirstOrDefaultAsync(x =>
            x.UserId == userId && x.OrganizationUnitId == organizationUnitId
        );
        return membership != null;
    }

    public virtual Task<bool> IsInOrganizationUnitAsync(
        IdentityUser user,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        return IsInOrganizationUnitAsync(user.Id, organizationUnit.Id);
    }

    public virtual async Task UpdateLastSignInTimeAsync(
        Guid userId,
        DateTimeOffset? signInTime = null
    )
    {
        var user = await FindByIdAsync(userId);
        if (user == null)
        {
            return;
        }

        user.LastSignInTime = signInTime ?? DateTimeOffset.UtcNow;
        await UpdateAsync(user);
    }

    protected virtual void EnsureOrganizationUnitDependencies()
    {
        if (
            _organizationUnitRepository == null ||
            _userOrganizationUnitRepository == null ||
            _unitOfWorkManager == null
        )
        {
            throw new AbpException(
                "Organization unit repositories are not registered. Register IOrganizationUnitRepository and the default repositories for the DbContext."
            );
        }
    }

    protected virtual async Task RemoveDynamicClaimCacheAsync(Guid userId, Guid? tenantId)
    {
        using (_currentTenant?.Change(tenantId))
        {
            await _dynamicClaimCache.RemoveAsync(
                AbpDynamicClaimCacheItem.CalculateCacheKey(userId, tenantId)
            );
        }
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
