using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.Identity;

public class IdentityRoleManager : RoleManager<IdentityRole, Guid>
{
    private readonly IdentityRoleStore _store;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IDistributedCache<AbpDynamicClaimCacheItem> _dynamicClaimCache;
    private readonly ICurrentTenant _currentTenant;

    public IdentityRoleManager(
        IdentityRoleStore store,
        IIdentityUserRepository userRepository,
        IDistributedCache<AbpDynamicClaimCacheItem> dynamicClaimCache,
        ICurrentTenant currentTenant
    )
        : base(store)
    {
        _store = store;
        _userRepository = userRepository;
        _dynamicClaimCache = dynamicClaimCache;
        _currentTenant = currentTenant;
    }

    public virtual async Task<IdentityRole> GetByIdAsync(Guid id)
    {
        var role = await FindByIdAsync(id);
        if (role == null)
        {
            throw new EntityNotFoundException(typeof(IdentityRole), id);
        }

        return role;
    }

    public override async Task<IdentityResult> CreateAsync(IdentityRole role)
    {
        role.NormalizedName = IdentityUser.Normalize(role.Name);

        var duplicateResult = await CheckDuplicateRoleNameAsync(role.Id, role.Name);
        if (!duplicateResult.Succeeded)
        {
            return duplicateResult;
        }

        return await base.CreateAsync(role);
    }

    public override async Task<IdentityResult> UpdateAsync(IdentityRole role)
    {
        role.NormalizedName = IdentityUser.Normalize(role.Name);

        var duplicateResult = await CheckDuplicateRoleNameAsync(role.Id, role.Name);
        if (!duplicateResult.Succeeded)
        {
            return duplicateResult;
        }

        var originalName = await _store.FindOriginalRoleNameAsync(role.Id);
        if (role.IsStatic &&
            originalName != null &&
            !string.Equals(originalName, role.Name, StringComparison.OrdinalIgnoreCase))
        {
            return IdentityResult.Failed($"Static role '{originalName}' can not be renamed.");
        }

        var usersInRole = await _userRepository.GetUsersInRoleAsync(
            originalName ?? role.Name
        );
        var result = await base.UpdateAsync(role);
        if (result.Succeeded)
        {
            await RemoveDynamicClaimCacheAsync(usersInRole, role.TenantId);
        }

        return result;
    }

    public override async Task<IdentityResult> DeleteAsync(IdentityRole role)
    {
        if (role.IsStatic)
        {
            return IdentityResult.Failed($"Static role '{role.Name}' can not be deleted.");
        }

        var usersInRole = await _userRepository.GetUsersInRoleAsync(role.Name);
        var result = await base.DeleteAsync(role);
        if (result.Succeeded)
        {
            await RemoveDynamicClaimCacheAsync(usersInRole, role.TenantId);
        }

        return result;
    }

    protected virtual async Task RemoveDynamicClaimCacheAsync(
        IEnumerable<IdentityUser> users,
        Guid? fallbackTenantId)
    {
        foreach (var user in users)
        {
            var tenantId = user.TenantId ?? fallbackTenantId;
            using (_currentTenant.Change(tenantId))
            {
                await _dynamicClaimCache.RemoveAsync(
                    AbpDynamicClaimCacheItem.CalculateCacheKey(user.Id, tenantId)
                );
            }
        }
    }

    public virtual async Task<IdentityResult> CheckDuplicateRoleNameAsync(
        Guid? expectedRoleId,
        string name
    )
    {
        var role = await FindByNameAsync(name);
        if (role != null && role.Id != expectedRoleId)
        {
            return IdentityResult.Failed($"Role name '{name}' is already taken.");
        }

        return IdentityResult.Success;
    }
}
