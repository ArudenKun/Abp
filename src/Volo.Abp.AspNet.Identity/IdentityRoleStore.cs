using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityRoleStore : IRoleStore<IdentityRole, Guid>, IQueryableRoleStore<IdentityRole, Guid>
{
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IRepository<IdentityUserRole, Guid> _userRoleRepository;
    private readonly IRepository<IdentityRoleClaim, Guid> _roleClaimRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public IdentityRoleStore(
        IIdentityRoleRepository roleRepository,
        IRepository<IdentityUserRole, Guid> userRoleRepository,
        IRepository<IdentityRoleClaim, Guid> roleClaimRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        _roleRepository = Check.NotNull(roleRepository, nameof(roleRepository));
        _userRoleRepository = Check.NotNull(userRoleRepository, nameof(userRoleRepository));
        _roleClaimRepository = Check.NotNull(roleClaimRepository, nameof(roleClaimRepository));
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public IQueryable<IdentityRole> Roles
    {
        get
        {
            return Volo.Abp.Threading.AsyncHelper.RunSync(() =>
                _unitOfWorkManager.WithUnitOfWorkAsync(() => _roleRepository.GetQueryableAsync())
            );
        }
    }

    public virtual Task CreateAsync(IdentityRole role)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            role.NormalizedName = IdentityUser.Normalize(role.Name);
            await _roleRepository.InsertAsync(role);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task UpdateAsync(IdentityRole role)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            role.NormalizedName = IdentityUser.Normalize(role.Name);
            await _roleRepository.UpdateAsync(role);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task DeleteAsync(IdentityRole role)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await _userRoleRepository.DeleteAsync(ur => ur.RoleId == role.Id);
            await _roleClaimRepository.DeleteAsync(rc => rc.RoleId == role.Id);
            await _roleRepository.DeleteAsync(role);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<string?> FindOriginalRoleNameAsync(Guid roleId)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _roleRepository.FindRoleNameByIdAsync(roleId)
        );
    }

    public virtual async Task<IdentityRole> FindByIdAsync(Guid roleId)
    {
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(() => _roleRepository.FindAsync(roleId)))!;
    }

    public virtual async Task<IdentityRole> FindByNameAsync(string roleName)
    {
        var normalizedName = IdentityUser.Normalize(roleName);
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(() =>
            _roleRepository.FindByNormalizedNameAsync(normalizedName)
        ))!;
    }

    public virtual void Dispose()
    {
    }
}
