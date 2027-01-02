using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class OrganizationUnitManager : ITransientDependency
{
    protected IOrganizationUnitRepository OrganizationUnitRepository { get; }
    protected IRepository<IdentityUserOrganizationUnit> UserOrganizationUnitRepository { get; }
    protected IRepository<OrganizationUnitRole> OrganizationUnitRoleRepository { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public OrganizationUnitManager(
        IOrganizationUnitRepository organizationUnitRepository,
        IRepository<IdentityUserOrganizationUnit> userOrganizationUnitRepository,
        IRepository<OrganizationUnitRole> organizationUnitRoleRepository,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        OrganizationUnitRepository = Check.NotNull(
            organizationUnitRepository,
            nameof(organizationUnitRepository)
        );
        UserOrganizationUnitRepository = Check.NotNull(
            userOrganizationUnitRepository,
            nameof(userOrganizationUnitRepository)
        );
        OrganizationUnitRoleRepository = Check.NotNull(
            organizationUnitRoleRepository,
            nameof(organizationUnitRoleRepository)
        );
        CurrentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task CreateAsync(OrganizationUnit organizationUnit)
    {
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        organizationUnit.SetDisplayName(organizationUnit.DisplayName);

        if (organizationUnit.Id == Guid.Empty)
        {
            throw new ArgumentException("Organization unit id must be provided.", nameof(organizationUnit));
        }

        if (organizationUnit.ParentId.HasValue)
        {
            if (organizationUnit.ParentId == organizationUnit.Id)
            {
                throw new UserFriendlyException("A organization unit can not be its own parent.");
            }

            await OrganizationUnitRepository.GetAsync(organizationUnit.ParentId.Value);
        }

        if (organizationUnit.TenantId == null)
        {
            organizationUnit.TenantId = CurrentTenant.Id;
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var code = await GetNextChildCodeAsync(organizationUnit.ParentId);
            organizationUnit.SetCode(code);
            if (organizationUnit.CreationTime == default)
            {
                organizationUnit.CreationTime = DateTime.Now;
            }

            await OrganizationUnitRepository.InsertAsync(organizationUnit);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task CreateManyAsync(List<OrganizationUnit> organizationUnits)
    {
        Check.NotNullOrEmpty(organizationUnits, nameof(organizationUnits));

        foreach (var organizationUnit in organizationUnits)
        {
            await CreateAsync(organizationUnit);
        }
    }

    public virtual async Task UpdateAsync(OrganizationUnit organizationUnit)
    {
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        organizationUnit.SetDisplayName(organizationUnit.DisplayName);
        organizationUnit.LastModificationTime = DateTime.Now;

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await OrganizationUnitRepository.UpdateAsync(organizationUnit);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task MoveAsync(Guid id, Guid? newParentId)
    {
        if (newParentId == id)
        {
            throw new UserFriendlyException("A organization unit can not be its own parent.");
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var organizationUnit = await OrganizationUnitRepository.GetAsync(id);
            if (newParentId.HasValue)
            {
                var parent = await OrganizationUnitRepository.GetAsync(newParentId.Value);
                if (parent.Code == organizationUnit.Code ||
                    parent.Code.StartsWith(organizationUnit.Code + ".", StringComparison.Ordinal))
                {
                    throw new UserFriendlyException(
                        "A organization unit can not be moved under its child."
                    );
                }
            }

            var oldCode = organizationUnit.Code;
            var newCode = await GetNextChildCodeAsync(newParentId);
            organizationUnit.SetParentId(newParentId);
            organizationUnit.SetCode(newCode);
            organizationUnit.LastModificationTime = DateTime.Now;

            await OrganizationUnitRepository.UpdateAsync(organizationUnit);

            if (!string.IsNullOrEmpty(oldCode))
            {
                var children = await OrganizationUnitRepository.GetAllChildrenWithParentCodeAsync(
                    oldCode,
                    organizationUnit.Id
                );
                foreach (var child in children)
                {
                    var childCode = child.Code;
                    if (childCode == oldCode ||
                        !childCode.StartsWith(oldCode + ".", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    child.SetCode(newCode + childCode.Substring(oldCode.Length));
                    child.LastModificationTime = DateTime.Now;
                    await OrganizationUnitRepository.UpdateAsync(child);
                }
            }

            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var organizationUnit = await OrganizationUnitRepository.FindAsync(id);
            if (organizationUnit == null)
            {
                return;
            }

            var children = await OrganizationUnitRepository.GetChildrenAsync(id);
            if (children.Count > 0)
            {
                throw new UserFriendlyException(
                    "Can not delete organization unit because it has children."
                );
            }

            await OrganizationUnitRepository.RemoveAllMembersAsync(organizationUnit);
            await OrganizationUnitRepository.RemoveAllRolesAsync(organizationUnit);
            await OrganizationUnitRepository.DeleteAsync(organizationUnit);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task<List<OrganizationUnit>> FindChildrenAsync(
        Guid? parentId,
        bool recursive = false
    )
    {
        if (!recursive)
        {
            return await OrganizationUnitRepository.GetChildrenAsync(parentId);
        }

        if (parentId == null)
        {
            return await OrganizationUnitRepository.GetListAsync(maxResultCount: int.MaxValue);
        }

        var parent = await OrganizationUnitRepository.GetAsync(parentId.Value);
        return await OrganizationUnitRepository.GetAllChildrenWithParentCodeAsync(
            parent.Code,
            parent.Id
        );
    }

    public virtual async Task<string?> GetCodeOrDefaultAsync(Guid id)
    {
        var organizationUnit = await OrganizationUnitRepository.FindAsync(id);
        return organizationUnit?.Code;
    }

    public virtual async Task<string> GetNextChildCodeAsync(Guid? parentId)
    {
        var lastChild = await GetLastChildOrNullAsync(parentId);
        if (lastChild != null)
        {
            return lastChild.CalculateNextCode();
        }

        if (parentId.HasValue)
        {
            var parent = await OrganizationUnitRepository.GetAsync(parentId.Value);
            return OrganizationUnit.AppendCode(parent.Code, OrganizationUnit.CreateCode(1));
        }

        return OrganizationUnit.CreateCode(1);
    }

    public virtual async Task<OrganizationUnit?> GetLastChildOrNullAsync(Guid? parentId)
    {
        var children = await OrganizationUnitRepository.GetChildrenAsync(parentId);
        return children.OrderByDescending(x => x.Code, StringComparer.Ordinal).FirstOrDefault();
    }

    public virtual async Task AddRoleToOrganizationUnitAsync(
        Guid roleId,
        Guid organizationUnitId
    )
    {
        Check.NotDefaultOrNull<Guid>(roleId, nameof(roleId));
        Check.NotDefaultOrNull<Guid>(organizationUnitId, nameof(organizationUnitId));

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var organizationUnit = await OrganizationUnitRepository.GetAsync(organizationUnitId);
            var existing = await OrganizationUnitRoleRepository.FirstOrDefaultAsync(x =>
                x.OrganizationUnitId == organizationUnitId && x.RoleId == roleId
            );
            if (existing != null)
            {
                return;
            }

            await OrganizationUnitRoleRepository.InsertAsync(
                new OrganizationUnitRole(
                    organizationUnitId,
                    roleId,
                    organizationUnit.TenantId ?? CurrentTenant.Id
                )
            );
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task AddRoleToOrganizationUnitAsync(
        IdentityRole role,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(role, nameof(role));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        return AddRoleToOrganizationUnitAsync(role.Id, organizationUnit.Id);
    }

    public virtual async Task RemoveRoleFromOrganizationUnitAsync(
        Guid roleId,
        Guid organizationUnitId
    )
    {
        Check.NotDefaultOrNull<Guid>(roleId, nameof(roleId));
        Check.NotDefaultOrNull<Guid>(organizationUnitId, nameof(organizationUnitId));

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await OrganizationUnitRoleRepository.DeleteAsync(x =>
                x.OrganizationUnitId == organizationUnitId && x.RoleId == roleId
            );
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task RemoveRoleFromOrganizationUnitAsync(
        IdentityRole role,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(role, nameof(role));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        return RemoveRoleFromOrganizationUnitAsync(role.Id, organizationUnit.Id);
    }

    public virtual async Task<bool> IsInOrganizationUnitAsync(
        IdentityUser user,
        OrganizationUnit organizationUnit
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(organizationUnit, nameof(organizationUnit));
        var membership = await UserOrganizationUnitRepository.FirstOrDefaultAsync(x =>
            x.UserId == user.Id && x.OrganizationUnitId == organizationUnit.Id
        );
        return membership != null;
    }
}
