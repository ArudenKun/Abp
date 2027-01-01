using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.Identity;

public class UserRoleFinder : IUserRoleFinder, ITransientDependency
{
    protected IIdentityUserRepository IdentityUserRepository { get; }
    protected IIdentityRoleRepository IdentityRoleRepository { get; }

    public UserRoleFinder(
        IIdentityUserRepository identityUserRepository,
        IIdentityRoleRepository identityRoleRepository)
    {
        IdentityUserRepository = identityUserRepository;
        IdentityRoleRepository = identityRoleRepository;
    }

    [Obsolete("Use GetRoleNamesAsync instead.")]
    public virtual async Task<string[]> GetRolesAsync(Guid userId)
    {
        return await GetRoleNamesAsync(userId);
    }

    public virtual async Task<string[]> GetRoleNamesAsync(Guid userId)
    {
        var roles = await IdentityUserRepository.GetRolesAsync(userId);
        return roles.Select(role => role.Name).ToArray();
    }

    public virtual async Task<List<UserFinderResult>> SearchUserAsync(
        string filter,
        int page = 1)
    {
        page = page < 1 ? 1 : page;
        var users = await IdentityUserRepository.GetListAsync(
            filter: filter,
            skipCount: (page - 1) * 10,
            maxResultCount: 10
        );
        return users.Select(user => new UserFinderResult
        {
            Id = user.Id,
            UserName = user.UserName
        }).ToList();
    }

    public virtual async Task<List<RoleFinderResult>> SearchRoleAsync(
        string filter,
        int page = 1)
    {
        page = page < 1 ? 1 : page;
        var roles = await IdentityRoleRepository.GetListAsync(
            filter: filter,
            skipCount: (page - 1) * 10,
            maxResultCount: 10
        );
        return roles.Select(role => new RoleFinderResult
        {
            Id = role.Id,
            RoleName = role.Name
        }).ToList();
    }

    public virtual async Task<List<UserFinderResult>> SearchUserByIdsAsync(Guid[] ids)
    {
        if (ids == null || ids.Length == 0)
        {
            return new List<UserFinderResult>();
        }

        var users = await IdentityUserRepository.GetListAsync(user => ids.Contains(user.Id));
        return users.Select(user => new UserFinderResult
        {
            Id = user.Id,
            UserName = user.UserName
        }).ToList();
    }

    public virtual async Task<List<RoleFinderResult>> SearchRoleByNamesAsync(string[] names)
    {
        if (names == null || names.Length == 0)
        {
            return new List<RoleFinderResult>();
        }

        var roles = await IdentityRoleRepository.GetListByNamesAsync(names);
        return roles.Select(role => new RoleFinderResult
        {
            Id = role.Id,
            RoleName = role.Name
        }).ToList();
    }
}
