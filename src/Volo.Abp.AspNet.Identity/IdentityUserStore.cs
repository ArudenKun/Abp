using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Newtonsoft.Json;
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
    private readonly IRepository<IdentityUserRole> _userRoleRepository;
    private readonly IRepository<IdentityUserClaim, Guid> _userClaimRepository;
    private readonly IRepository<IdentityUserLogin> _userLoginRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDistributedCache<AbpDynamicClaimCacheItem> _dynamicClaimCache;
    private readonly ICurrentTenant _currentTenant;
    private readonly IIdentityUserTokenRepository? _tokenRepository;
    private readonly IIdentityUserPasskeyRepository? _passkeyRepository;
    private readonly IIdentityUserPasswordHistoryRepository? _passwordHistoryRepository;
    private readonly IRepository<IdentityUserOrganizationUnit>? _userOrganizationUnitRepository;

    public IdentityUserStore(
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IRepository<IdentityUserRole> userRoleRepository,
        IRepository<IdentityUserClaim, Guid> userClaimRepository,
        IRepository<IdentityUserLogin> userLoginRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IDistributedCache<AbpDynamicClaimCacheItem> dynamicClaimCache,
        ICurrentTenant currentTenant,
        IIdentityUserTokenRepository? tokenRepository = null,
        IIdentityUserPasskeyRepository? passkeyRepository = null,
        IIdentityUserPasswordHistoryRepository? passwordHistoryRepository = null,
        IRepository<IdentityUserOrganizationUnit>? userOrganizationUnitRepository = null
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
        _tokenRepository = tokenRepository;
        _passkeyRepository = passkeyRepository;
        _passwordHistoryRepository = passwordHistoryRepository;
        _userOrganizationUnitRepository = userOrganizationUnitRepository;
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
            await RecordPasswordHistoryAsync(user);
        });
    }

    public virtual Task UpdateAsync(IdentityUser user)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            user.SetNormalizedNames();
            await _userRepository.UpdateAsync(user);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
            await RecordPasswordHistoryAsync(user);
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
            if (_userOrganizationUnitRepository != null)
            {
                await _userOrganizationUnitRepository.DeleteAsync(x => x.UserId == user.Id);
            }
            if (_passkeyRepository != null)
            {
                await _passkeyRepository.DeleteAllAsync(user.Id);
            }
            if (_tokenRepository != null)
            {
                await _tokenRepository.DeleteAsync(x => x.UserId == user.Id);
            }
            if (_passwordHistoryRepository != null)
            {
                await _passwordHistoryRepository.DeleteAsync(x => x.UserId == user.Id);
            }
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

            var existingForProvider = await _userLoginRepository.FirstOrDefaultAsync(
                ul => ul.UserId == user.Id && ul.LoginProvider == login.LoginProvider
            );
            if (existingForProvider != null)
            {
                throw new AbpException(
                    $"The user already has an external login for provider '{login.LoginProvider}'."
                );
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

    public virtual Task<string?> GetTokenAsync(
        IdentityUser user,
        string loginProvider,
        string name
    )
    {
        Check.NotNull(user, nameof(user));
        if (_tokenRepository == null)
        {
            return Task.FromResult<string?>(null);
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
            (await _tokenRepository.FindAsync(user.Id, loginProvider, name))?.Value
        );
    }

    public virtual Task SetTokenAsync(
        IdentityUser user,
        string loginProvider,
        string name,
        string? value
    )
    {
        Check.NotNull(user, nameof(user));
        if (_tokenRepository == null)
        {
            return Task.CompletedTask;
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var token = await _tokenRepository.FindAsync(user.Id, loginProvider, name);
            if (token == null)
            {
                await _tokenRepository.InsertAsync(
                    new IdentityUserToken(
                        user.Id,
                        loginProvider,
                        name,
                        value,
                        user.TenantId
                    )
                );
            }
            else
            {
                token.Value = value;
                await _tokenRepository.UpdateAsync(token);
            }

            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task RemoveTokenAsync(IdentityUser user, string loginProvider, string name)
    {
        Check.NotNull(user, nameof(user));
        if (_tokenRepository == null)
        {
            return Task.CompletedTask;
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var token = await _tokenRepository.FindAsync(user.Id, loginProvider, name);
            if (token == null)
            {
                return;
            }

            await _tokenRepository.DeleteAsync(token);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<List<IdentityUserToken>> GetTokensAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        if (_tokenRepository == null)
        {
            return Task.FromResult(new List<IdentityUserToken>());
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _tokenRepository.GetListAsync(user.Id)
        );
    }

    public virtual Task<List<IdentityUserPasskey>> GetPasskeysAsync(IdentityUser user)
    {
        Check.NotNull(user, nameof(user));
        if (_passkeyRepository == null)
        {
            return Task.FromResult(new List<IdentityUserPasskey>());
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _passkeyRepository.GetListAsync(user.Id)
        );
    }

    public virtual Task<IdentityUserPasskey?> FindPasskeyAsync(
        IdentityUser user,
        byte[] credentialId
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(credentialId, nameof(credentialId));
        if (_passkeyRepository == null)
        {
            return Task.FromResult<IdentityUserPasskey?>(null);
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var passkey = await _passkeyRepository.FindByCredentialIdAsync(credentialId);
            return passkey != null && passkey.UserId == user.Id ? passkey : null;
        });
    }

    public virtual Task<IdentityUser?> FindByPasskeyIdAsync(byte[] credentialId)
    {
        Check.NotNull(credentialId, nameof(credentialId));
        if (_passkeyRepository == null)
        {
            return Task.FromResult<IdentityUser?>(null);
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var passkey = await _passkeyRepository.FindByCredentialIdAsync(credentialId);
            return passkey == null ? null : await _userRepository.FindAsync(passkey.UserId);
        });
    }

    public virtual Task AddOrUpdatePasskeyAsync(
        IdentityUser user,
        byte[] credentialId,
        IdentityPasskeyData data
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(credentialId, nameof(credentialId));
        Check.NotNull(data, nameof(data));
        if (_passkeyRepository == null)
        {
            return Task.CompletedTask;
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var passkey = await _passkeyRepository.FindByCredentialIdAsync(credentialId);
            var json = JsonConvert.SerializeObject(data);
            if (passkey == null)
            {
                await _passkeyRepository.InsertAsync(
                    new IdentityUserPasskey(user.Id, credentialId, json, user.TenantId)
                );
            }
            else
            {
                if (passkey.UserId != user.Id)
                {
                    throw new AbpException(
                        "This passkey credential is already registered to another user."
                    );
                }

                passkey.Data = json;
                await _passkeyRepository.UpdateAsync(passkey);
            }

            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task RemovePasskeyAsync(IdentityUser user, byte[] credentialId)
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(credentialId, nameof(credentialId));
        if (_passkeyRepository == null)
        {
            return Task.CompletedTask;
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _passkeyRepository.DeleteAsync(user.Id, credentialId);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<List<IdentityUserPasswordHistory>> GetPasswordHistoriesAsync(
        IdentityUser user
    )
    {
        Check.NotNull(user, nameof(user));
        if (_passwordHistoryRepository == null)
        {
            return Task.FromResult(new List<IdentityUserPasswordHistory>());
        }

        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _passwordHistoryRepository.GetListAsync(user.Id)
        );
    }

    protected virtual async Task RecordPasswordHistoryAsync(IdentityUser user)
    {
        if (_passwordHistoryRepository == null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return;
        }

        if (await _passwordHistoryRepository.IsPasswordUsedBeforeAsync(
                user.Id,
                user.PasswordHash
            ))
        {
            return;
        }

        await _passwordHistoryRepository.InsertAsync(
            new IdentityUserPasswordHistory(user.Id, user.PasswordHash, user.TenantId)
        );
        await _unitOfWorkManager.Current!.SaveChangesAsync();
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
