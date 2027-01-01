using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.Identity;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.PermissionManagement;

public class RoleResourcePermissionManagementProvider : ResourcePermissionManagementProvider
{
    public override string Name => RoleResourcePermissionValueProvider.ProviderName;

    protected IUserRoleFinder UserRoleFinder { get; }

    public RoleResourcePermissionManagementProvider(
        IResourcePermissionGrantRepository resourcePermissionGrantRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IUserRoleFinder userRoleFinder)
        : base(resourcePermissionGrantRepository, guidGenerator, currentTenant)
    {
        UserRoleFinder = Check.NotNull(userRoleFinder, nameof(userRoleFinder));
    }

    public override async Task<ResourcePermissionValueProviderGrantInfo> CheckAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var multipleGrantInfo = await CheckAsync(
            new[] { name },
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );
        return multipleGrantInfo.Result.Values.First();
    }

    public override async Task<MultipleResourcePermissionValueProviderGrantInfo> CheckAsync(
        string[] names,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var result = new MultipleResourcePermissionValueProviderGrantInfo(names);
        var grants = new List<ResourcePermissionGrant>();

        if (providerName == Name)
        {
            grants.AddRange(
                await ResourcePermissionGrantRepository.GetListAsync(
                    names,
                    resourceName,
                    resourceKey,
                    providerName,
                    providerKey
                )
            );
        }

        if (providerName == UserResourcePermissionValueProvider.ProviderName &&
            Guid.TryParse(providerKey, out var userId))
        {
            var roleNames = await UserRoleFinder.GetRoleNamesAsync(userId);
            foreach (var roleName in roleNames)
            {
                grants.AddRange(
                    await ResourcePermissionGrantRepository.GetListAsync(
                        names,
                        resourceName,
                        resourceKey,
                        Name,
                        roleName
                    )
                );
            }
        }

        grants = grants.Distinct().ToList();
        if (!grants.Any())
        {
            return result;
        }

        foreach (var permissionName in names)
        {
            var grant = grants.FirstOrDefault(x => x.Name == permissionName);
            if (grant != null)
            {
                result.Result[permissionName] = new ResourcePermissionValueProviderGrantInfo(
                    true,
                    grant.ProviderKey
                );
            }
        }

        return result;
    }
}
