using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.ObjectExtending;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity;

[Authorize("AbpIdentity.Users")]
public class IdentityUserAppService : IdentityAppServiceBase, IIdentityUserAppService
{
    protected IdentityUserManager UserManager { get; }
    protected IIdentityUserRepository UserRepository { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected IPermissionGrantRepository PermissionGrantRepository { get; }
    protected IResourcePermissionManager ResourcePermissionManager { get; }

    public IdentityUserAppService(
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IPermissionGrantRepository permissionGrantRepository,
        IResourcePermissionManager resourcePermissionManager
    )
    {
        UserManager = userManager;
        UserRepository = userRepository;
        RoleRepository = roleRepository;
        PermissionGrantRepository = permissionGrantRepository;
        ResourcePermissionManager = resourcePermissionManager;
    }

    public virtual async Task<IdentityUserDto> GetAsync(Guid id)
    {
        var user = await UserManager.GetByIdAsync(id);
        return MapToDto(user);
    }

    public virtual async Task<PagedResultDto<IdentityUserDto>> GetListAsync(GetIdentityUsersInput input)
    {
        input ??= new GetIdentityUsersInput();

        var count = await UserRepository.GetCountAsync(input.Filter);
        var users = await UserRepository.GetListAsync(
            input.Sorting,
            input.MaxResultCount,
            input.SkipCount,
            input.Filter
        );

        return new PagedResultDto<IdentityUserDto>(
            count,
            users.Select(MapToDto).ToList()
        );
    }

    public virtual async Task<ListResultDto<IdentityRoleDto>> GetRolesAsync(Guid id)
    {
        var roles = await UserRepository.GetRolesAsync(id);
        return new ListResultDto<IdentityRoleDto>(
            roles.Select(MapRoleToDto).ToList()
        );
    }

    public virtual async Task<ListResultDto<IdentityRoleDto>> GetAssignableRolesAsync()
    {
        var roles = await RoleRepository.GetListAsync(maxResultCount: int.MaxValue);
        return new ListResultDto<IdentityRoleDto>(
            roles.OrderBy(role => role.Name).Select(MapRoleToDto).ToList()
        );
    }

    [Authorize("AbpIdentity.Users.Create")]
    public virtual async Task<IdentityUserDto> CreateAsync(IdentityUserCreateDto input)
    {
        var user = new IdentityUser(
            GuidGenerator.Create(),
            input.UserName,
            input.Email,
            CurrentTenant.Id
        );

        user.Name = input.Name?.Trim() ?? string.Empty;
        user.Surname = input.Surname?.Trim() ?? string.Empty;
        user.SetIsActive(input.IsActive);

        (await UserManager.CreateAsync(user, input.Password)).CheckErrors();

        await UpdateUserByInputAsync(user, input);

        if (input.RoleNames != null)
        {
            (await UserManager.SetRolesAsync(user, input.RoleNames)).CheckErrors();
        }

        (await UserManager.UpdateAsync(user)).CheckErrors();
        await CurrentUnitOfWork!.SaveChangesAsync();

        return MapToDto(user);
    }

    [Authorize("AbpIdentity.Users.Update")]
    public virtual async Task<IdentityUserDto> UpdateAsync(Guid id, IdentityUserUpdateDto input)
    {
        var user = await UserManager.GetByIdAsync(id);

        if (!string.Equals(user.UserName, input.UserName, StringComparison.Ordinal))
        {
            (await UserManager.SetUserNameAsync(user, input.UserName)).CheckErrors();
        }

        await UpdateUserByInputAsync(user, input);

        if (!string.IsNullOrWhiteSpace(input.Password))
        {
            (await UserManager.ChangePasswordAsync(user, input.Password)).CheckErrors();
        }

        if (input.RoleNames != null)
        {
            (await UserManager.SetRolesAsync(user, input.RoleNames)).CheckErrors();
        }

        (await UserManager.UpdateAsync(user)).CheckErrors();
        await CurrentUnitOfWork!.SaveChangesAsync();

        return MapToDto(user);
    }

    [Authorize("AbpIdentity.Users.Delete")]
    public virtual async Task DeleteAsync(Guid id)
    {
        if (CurrentUser.Id == id)
        {
            throw new UserFriendlyException("You can not delete your own user account.");
        }

        var user = await UserManager.FindByIdAsync(id);
        if (user != null)
        {
            var userGrants = await PermissionGrantRepository.GetListAsync(
                UserPermissionValueProvider.ProviderName,
                id.ToString()
            );
            foreach (var userGrant in userGrants)
            {
                await PermissionGrantRepository.DeleteAsync(userGrant);
            }
            await ResourcePermissionManager.DeleteAsync(
                Volo.Abp.Authorization.Permissions.Resources.UserResourcePermissionValueProvider
                    .ProviderName,
                id.ToString()
            );
            (await UserManager.DeleteAsync(user)).CheckErrors();
        }
    }

    [Authorize("AbpIdentity.Users.Update")]
    public virtual async Task UpdateRolesAsync(Guid id, IdentityUserUpdateRolesDto input)
    {
        var user = await UserManager.GetByIdAsync(id);
        (await UserManager.SetRolesAsync(user, input.RoleNames ?? Array.Empty<string>())).CheckErrors();
        (await UserManager.UpdateAsync(user)).CheckErrors();
    }

    public virtual async Task<IdentityUserDto> FindByUsernameAsync(string userName)
    {
        var user = await UserManager.FindByNameAsync(userName);
        return MapToDto(user ?? throw new UserFriendlyException("User not found."));
    }

    public virtual async Task<IdentityUserDto> FindByEmailAsync(string email)
    {
        var user = await UserManager.FindByEmailAsync(email);
        return MapToDto(user ?? throw new UserFriendlyException("User not found."));
    }

    public virtual async Task<IdentityUserDto> FindByIdAsync(Guid id)
    {
        var user = await UserManager.FindByIdAsync(id);
        return MapToDto(user ?? throw new UserFriendlyException("User not found."));
    }

    protected virtual async Task UpdateUserByInputAsync(
        IdentityUser user,
        IdentityUserCreateOrUpdateDtoBase input
    )
    {
        if (!string.Equals(user.Email, input.Email, StringComparison.OrdinalIgnoreCase))
        {
            (await UserManager.SetEmailAsync(user, input.Email)).CheckErrors();
        }

        if (!string.Equals(user.PhoneNumber, input.PhoneNumber, StringComparison.OrdinalIgnoreCase))
        {
            (await UserManager.SetPhoneNumberAsync(user, input.PhoneNumber ?? string.Empty)).CheckErrors();
        }

        (await UserManager.SetLockoutEnabledAsync(user, input.LockoutEnabled)).CheckErrors();

        if (CurrentUser.Id != user.Id)
        {
            user.SetIsActive(input.IsActive);
        }

        user.Name = input.Name?.Trim() ?? string.Empty;
        user.Surname = input.Surname?.Trim() ?? string.Empty;

        input.MapExtraPropertiesTo(user);

        (await UserManager.UpdateAsync(user)).CheckErrors();
    }

    protected virtual IdentityUserDto MapToDto(IdentityUser user)
    {
        return ObjectMapper.Map<IdentityUser, IdentityUserDto>(user);
    }

    protected virtual IdentityRoleDto MapRoleToDto(IdentityRole role)
    {
        return ObjectMapper.Map<IdentityRole, IdentityRoleDto>(role);
    }
}
