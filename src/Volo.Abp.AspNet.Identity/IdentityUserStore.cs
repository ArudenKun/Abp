using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserStore :
    IUserStore<IdentityUser, Guid>,
    IUserPasswordStore<IdentityUser, Guid>,
    IUserEmailStore<IdentityUser, Guid>,
    IUserRoleStore<IdentityUser, Guid>,
    IUserLockoutStore<IdentityUser, Guid>,
    IUserPhoneNumberStore<IdentityUser, Guid>,
    IUserSecurityStampStore<IdentityUser, Guid>,
    IUserTwoFactorStore<IdentityUser, Guid>,
    IUserClaimStore<IdentityUser, Guid>,
    IUserLoginStore<IdentityUser, Guid>,
    IQueryableUserStore<IdentityUser, Guid>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IRepository<IdentityUserRole, Guid> _userRoleRepository;
    private readonly IRepository<IdentityUserClaim, Guid> _userClaimRepository;
    private readonly IRepository<IdentityUserLogin> _userLoginRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDistributedCache<AbpDynamicClaimCacheItem> _dynamicClaimCache;
    private readonly ICurrentTenant _currentTenant;

    public IdentityUserStore(
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IRepository<IdentityUserRole, Guid> userRoleRepository,
        IRepository<IdentityUserClaim, Guid> userClaimRepository,
        IRepository<IdentityUserLogin> userLoginRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IDistributedCache<AbpDynamicClaimCacheItem> dynamicClaimCache,
        ICurrentTenant currentTenant
    )
    {
        _userRepository = Check.NotNull(userRepository, nameof(userRepository));
        _roleRepository = Check.NotNull(roleRepository, nameof(roleRepository));
        _userRoleRepository = Check.NotNull(userRoleRepository, nameof(userRoleRepository));
        _userClaimRepository = Check.NotNull(userClaimRepository, nameof(userClaimRepository));
        _userLoginRepository = Check.NotNull(userLoginRepository, nameof(userLoginRepository));
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        _dynamicClaimCache = Check.NotNull(dynamicClaimCache, nameof(dynamicClaimCache));
        _currentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
    }

    public IQueryable<IdentityUser> Users
    {
        get
        {
            return Volo.Abp.Threading.AsyncHelper.RunSync(() =>
                _unitOfWorkManager.WithUnitOfWorkAsync(() => _userRepository.GetQueryableAsync())
            );
        }
    }

    public virtual Task CreateAsync(IdentityUser user)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            user.SetNormalizedNames();
            await _userRepository.InsertAsync(user);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task UpdateAsync(IdentityUser user)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            user.SetNormalizedNames();
            await _userRepository.UpdateAsync(user);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual Task DeleteAsync(IdentityUser user)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _userRoleRepository.DeleteAsync(ur => ur.UserId == user.Id);
            await _userClaimRepository.DeleteAsync(uc => uc.UserId == user.Id);
            await _userLoginRepository.DeleteAsync(ul => ul.UserId == user.Id);
            await _userRepository.DeleteAsync(user);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual async Task<IdentityUser> FindByIdAsync(Guid userId)
    {
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(() => _userRepository.FindAsync(userId)))!;
    }

    public virtual async Task<IdentityUser> FindByNameAsync(string userName)
    {
        var normalizedUserName = NormalizeKey(userName);
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _userRepository.FindByNormalizedUserNameAsync(normalizedUserName)
        ))!;
    }

    public virtual async Task<IdentityUser> FindByEmailAsync(string email)
    {
        var normalizedEmail = NormalizeKey(email);
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _userRepository.FindByNormalizedEmailAsync(normalizedEmail)
        ))!;
    }

    public virtual Task<string?> FindOriginalUserNameAsync(Guid userId)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _userRepository.FindUserNameByIdAsync(userId)
        );
    }

    public virtual Task<IdentityUser?> FindByNameOrEmailAsync(string userNameOrEmailAddress)
    {
        var normalized = NormalizeKey(userNameOrEmailAddress);
        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _userRepository.FindByUserNameOrEmailAsync(normalized)
        );
    }

    public virtual Task SetPasswordHashAsync(IdentityUser user, string passwordHash)
    {
        Check.NotNull(user, nameof(user));
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public virtual Task<string> GetPasswordHashAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.PasswordHash);
    }

    public virtual Task<bool> HasPasswordAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));
    }

    public virtual Task SetEmailAsync(IdentityUser user, string email)
    {
        Check.NotNull(user, nameof(user));
        user.Email = email;
        user.NormalizedEmail = NormalizeKey(email);
        return Task.CompletedTask;
    }

    public virtual Task<string> GetEmailAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.Email);
    }

    public virtual Task<bool> GetEmailConfirmedAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.EmailConfirmed);
    }

    public virtual Task SetEmailConfirmedAsync(IdentityUser user, bool confirmed)
    {
        Check.NotNull(user, nameof(user));
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    public virtual Task AddToRoleAsync(IdentityUser user, string roleName)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var role = await GetRoleByNameAsync(roleName);
            var exists = await _userRoleRepository.FirstOrDefaultAsync(
                ur => ur.UserId == user.Id && ur.RoleId == role.Id
            );
            if (exists == null)
            {
                await _userRoleRepository.InsertAsync(
                    new IdentityUserRole(user.Id, role.Id, user.TenantId)
                );
                await _unitOfWorkManager.Current!.SaveChangesAsync();
                await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
            }
        });
    }

    public virtual Task RemoveFromRoleAsync(IdentityUser user, string roleName)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var role = await GetRoleByNameAsync(roleName);
            await _userRoleRepository.DeleteAsync(
                ur => ur.UserId == user.Id && ur.RoleId == role.Id
            );
            await _unitOfWorkManager.Current!.SaveChangesAsync();
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual async Task<IList<string>> GetRolesAsync(IdentityUser user)
    {
        var roles = await _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _userRepository.GetRolesAsync(user.Id)
        );
        return roles.Select(role => role.Name).ToList();
    }

    public virtual async Task<bool> IsInRoleAsync(IdentityUser user, string roleName)
    {
        return (await GetRolesAsync(user)).Any(role =>
            string.Equals(role, roleName, StringComparison.OrdinalIgnoreCase)
        );
    }

    public virtual Task AddLoginAsync(IdentityUser user, UserLoginInfo login)
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(login, nameof(login));

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var existing = await _userLoginRepository.FirstOrDefaultAsync(
                ul => ul.LoginProvider == login.LoginProvider &&
                      ul.ProviderKey == login.ProviderKey
            );

            if (existing != null)
            {
                if (existing.UserId != user.Id)
                {
                    throw new AbpException(
                        $"The external login '{login.LoginProvider}' with provider key '{login.ProviderKey}' is already linked to another user."
                    );
                }

                return;
            }

            await _userLoginRepository.InsertAsync(
                new IdentityUserLogin(
                    user.Id,
                    login.LoginProvider,
                    login.ProviderKey,
                    login.LoginProvider,
                    user.TenantId
                )
            );
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task RemoveLoginAsync(IdentityUser user, UserLoginInfo login)
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(login, nameof(login));

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _userLoginRepository.DeleteAsync(
                ul => ul.UserId == user.Id &&
                      ul.LoginProvider == login.LoginProvider &&
                      ul.ProviderKey == login.ProviderKey
            );
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<IList<UserLoginInfo>> GetLoginsAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var logins = await _userLoginRepository.GetListAsync(ul => ul.UserId == user.Id);
            return (IList<UserLoginInfo>)logins
                .Select(ul => new UserLoginInfo(ul.LoginProvider, ul.ProviderKey))
                .ToList();
        });
    }

    public virtual async Task<IdentityUser> FindAsync(UserLoginInfo login)
    {
        Check.NotNull(login, nameof(login));

        return await _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var userLogin = await _userLoginRepository.FirstOrDefaultAsync(
                ul => ul.LoginProvider == login.LoginProvider &&
                      ul.ProviderKey == login.ProviderKey
            );

            if (userLogin == null)
            {
                return null!;
            }

            return (await _userRepository.FindAsync(userLogin.UserId))!;
        });
    }

    public virtual async Task<IdentityUser?> FindByLoginAsync(
        string loginProvider,
        string providerKey
    )
    {
        Check.NotNullOrWhiteSpace(loginProvider, nameof(loginProvider));
        Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey));

        return await FindAsync(new UserLoginInfo(loginProvider, providerKey));
    }

    public virtual Task<DateTimeOffset> GetLockoutEndDateAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.LockoutEnd ?? DateTimeOffset.MinValue);
    }

    public virtual Task SetLockoutEndDateAsync(IdentityUser user, DateTimeOffset lockoutEnd)
    {
        Check.NotNull(user, nameof(user));
        user.LockoutEnd = lockoutEnd == DateTimeOffset.MinValue
            ? null
            : lockoutEnd.ToUniversalTime();
        return Task.CompletedTask;
    }

    public virtual Task<int> IncrementAccessFailedCountAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        user.AccessFailedCount++;
        return Task.FromResult(user.AccessFailedCount);
    }

    public virtual Task ResetAccessFailedCountAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    public virtual Task<int> GetAccessFailedCountAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.AccessFailedCount);
    }

    public virtual Task<bool> GetLockoutEnabledAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.LockoutEnabled);
    }

    public virtual Task SetLockoutEnabledAsync(IdentityUser user, bool enabled)
    {
        Check.NotNull(user, nameof(user));
        user.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }

    public virtual Task SetPhoneNumberAsync(IdentityUser user, string phoneNumber)
    {
        Check.NotNull(user, nameof(user));
        user.PhoneNumber = phoneNumber;
        return Task.CompletedTask;
    }

    public virtual Task<string> GetPhoneNumberAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.PhoneNumber);
    }

    public virtual Task<bool> GetPhoneNumberConfirmedAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.PhoneNumberConfirmed);
    }

    public virtual Task SetPhoneNumberConfirmedAsync(IdentityUser user, bool confirmed)
    {
        Check.NotNull(user, nameof(user));
        user.PhoneNumberConfirmed = confirmed;
        return Task.CompletedTask;
    }

    public virtual Task SetSecurityStampAsync(IdentityUser user, string stamp)
    {
        Check.NotNull(user, nameof(user));
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public virtual Task<string> GetSecurityStampAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.SecurityStamp);
    }

    public virtual Task<IList<Claim>> GetClaimsAsync(IdentityUser user)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var claims = await _userClaimRepository.GetListAsync(uc => uc.UserId == user.Id);
            return (IList<Claim>)claims
                .Select(uc => new Claim(uc.ClaimType, uc.ClaimValue))
                .ToList();
        });
    }

    public virtual Task AddClaimAsync(IdentityUser user, Claim claim)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _userClaimRepository.InsertAsync(
                new IdentityUserClaim(Guid.NewGuid(), user.Id, claim, user.TenantId)
            );
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual Task RemoveClaimAsync(IdentityUser user, Claim claim)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _userClaimRepository.DeleteAsync(
                uc => uc.UserId == user.Id &&
                      uc.ClaimType == claim.Type &&
                      uc.ClaimValue == claim.Value
            );
            await RemoveDynamicClaimCacheAsync(user.Id, user.TenantId);
        });
    }

    public virtual void Dispose()
    {
    }

    protected virtual string NormalizeKey(string key)
    {
        return IdentityUser.Normalize(key);
    }

    protected virtual async Task RemoveDynamicClaimCacheAsync(Guid userId, Guid? tenantId)
    {
        using (_currentTenant.Change(tenantId))
        {
            await _dynamicClaimCache.RemoveAsync(
                AbpDynamicClaimCacheItem.CalculateCacheKey(userId, tenantId)
            );
        }
    }

    protected virtual async Task<IdentityRole> GetRoleByNameAsync(string roleName)
    {
        var normalizedName = NormalizeKey(roleName);
        var role = await _roleRepository.FindByNormalizedNameAsync(normalizedName);
        if (role == null)
        {
            throw new AbpException("Could not find a role with name: " + roleName);
        }

        return role;
    }

    public virtual Task<bool> GetTwoFactorEnabledAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        return Task.FromResult(user.TwoFactorEnabled);
    }

    public virtual Task SetTwoFactorEnabledAsync(IdentityUser user, bool enabled)
    {
        Check.NotNull(user, nameof(user));
        user.TwoFactorEnabled = enabled;
        return Task.CompletedTask;
    }
}
