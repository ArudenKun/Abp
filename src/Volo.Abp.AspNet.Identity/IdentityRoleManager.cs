using System;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.Identity;

public class IdentityRoleManager : RoleManager<IdentityRole, Guid>
{
    private readonly IdentityRoleStore _store;

    public IdentityRoleManager(IdentityRoleStore store)
        : base(store)
    {
        _store = store;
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

        return await base.UpdateAsync(role);
    }

    public override async Task<IdentityResult> DeleteAsync(IdentityRole role)
    {
        if (role.IsStatic)
        {
            return IdentityResult.Failed($"Static role '{role.Name}' can not be deleted.");
        }

        return await base.DeleteAsync(role);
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
