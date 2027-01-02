using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.ObjectExtending;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity;

[Authorize("AbpIdentity.Roles")]
public class IdentityRoleAppService : IdentityAppServiceBase, IIdentityRoleAppService
{
    protected IdentityRoleManager RoleManager { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected IPermissionGrantRepository PermissionGrantRepository { get; }
    protected IResourcePermissionManager ResourcePermissionManager { get; }
    protected IResourcePermissionGrantRepository ResourcePermissionGrantRepository { get; }

    public IdentityRoleAppService(
        IdentityRoleManager roleManager,
        IIdentityRoleRepository roleRepository,
        IPermissionGrantRepository permissionGrantRepository,
        IResourcePermissionManager resourcePermissionManager,
        IResourcePermissionGrantRepository resourcePermissionGrantRepository
    )
    {
        RoleManager = roleManager;
        RoleRepository = roleRepository;
        PermissionGrantRepository = permissionGrantRepository;
        ResourcePermissionManager = resourcePermissionManager;
        ResourcePermissionGrantRepository = resourcePermissionGrantRepository;
    }

    public virtual async Task<IdentityRoleDto> GetAsync(Guid id)
    {
        var role = await RoleManager.GetByIdAsync(id);
        return MapToDto(role);
    }

    public virtual async Task<ListResultDto<IdentityRoleDto>> GetAllListAsync()
    {
        var roles = await RoleRepository.GetListAsync(maxResultCount: int.MaxValue);
        return new ListResultDto<IdentityRoleDto>(roles.Select(MapToDto).ToList());
    }

    public virtual async Task<PagedResultDto<IdentityRoleDto>> GetListAsync(GetIdentityRolesInput input)
    {
        input ??= new GetIdentityRolesInput();

        var count = await RoleRepository.GetCountAsync(input.Filter);
        var roles = await RoleRepository.GetListAsync(
            input.Sorting,
            input.MaxResultCount,
            input.SkipCount,
            input.Filter
        );

        return new PagedResultDto<IdentityRoleDto>(
            count,
            roles.Select(MapToDto).ToList()
        );
    }

    [Authorize("AbpIdentity.Roles.Create")]
    public virtual async Task<IdentityRoleDto> CreateAsync(IdentityRoleCreateDto input)
    {
        var role = new IdentityRole(
            GuidGenerator.Create(),
            input.Name,
            CurrentTenant.Id
        )
        {
            IsDefault = input.IsDefault,
            IsPublic = input.IsPublic
        };

        input.MapExtraPropertiesTo(role);

        (await RoleManager.CreateAsync(role)).CheckErrors();
        await CurrentUnitOfWork!.SaveChangesAsync();

        return MapToDto(role);
    }

    [Authorize("AbpIdentity.Roles.Update")]
    public virtual async Task<IdentityRoleDto> UpdateAsync(Guid id, IdentityRoleUpdateDto input)
    {
        var role = await RoleManager.GetByIdAsync(id);
        var originalRoleName = role.Name;
        var roleRenamed = !string.Equals(role.Name, input.Name, StringComparison.Ordinal);

        if (roleRenamed)
        {
            role.ChangeName(input.Name);
        }

        role.IsDefault = input.IsDefault;
        role.IsPublic = input.IsPublic;

        input.MapExtraPropertiesTo(role);

        (await RoleManager.UpdateAsync(role)).CheckErrors();
        await CurrentUnitOfWork!.SaveChangesAsync();

        if (roleRenamed)
        {
            var resourceGrants = await ResourcePermissionGrantRepository.GetListAsync(
                Volo.Abp.Authorization.Permissions.Resources.RoleResourcePermissionValueProvider
                    .ProviderName,
                originalRoleName
            );
            foreach (var resourceGrant in resourceGrants)
            {
                await ResourcePermissionManager.UpdateProviderKeyAsync(
                    resourceGrant,
                    role.Name
                );
            }
        }

        return MapToDto(role);
    }

    [Authorize("AbpIdentity.Roles.Delete")]
    public virtual async Task DeleteAsync(Guid id)
    {
        var role = await RoleManager.FindByIdAsync(id);
        if (role != null)
        {
            var users = await UserRepositoryForRoleCheck(role.Name);
            if (users.Any())
            {
                throw new UserFriendlyException(
                    $"Role '{role.Name}' is assigned to users and can not be deleted."
                );
            }

            var roleGrants = await PermissionGrantRepository.GetListAsync(
                RolePermissionValueProvider.ProviderName,
                role.Name
            );
            foreach (var roleGrant in roleGrants)
            {
                await PermissionGrantRepository.DeleteAsync(roleGrant);
            }
            await ResourcePermissionManager.DeleteAsync(
                Volo.Abp.Authorization.Permissions.Resources.RoleResourcePermissionValueProvider
                    .ProviderName,
                role.Name
            );
            (await RoleManager.DeleteAsync(role)).CheckErrors();
        }
    }

    protected virtual Task<System.Collections.Generic.List<IdentityUser>> UserRepositoryForRoleCheck(
        string roleName
    )
    {
        // The user role check is performed through a small helper resolved from the
        // current scope to avoid adding a circular dependency between role and user services.
        var userRepository = LazyServiceProvider.LazyGetRequiredService<IIdentityUserRepository>();
        return userRepository.GetUsersInRoleAsync(roleName);
    }

    protected virtual IdentityRoleDto MapToDto(IdentityRole role)
    {
        return ObjectMapper.Map<IdentityRole, IdentityRoleDto>(role);
    }
}
