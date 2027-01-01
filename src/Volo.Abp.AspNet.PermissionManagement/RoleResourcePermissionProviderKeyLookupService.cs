using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Localization;
using Volo.Abp.Localization;

namespace Volo.Abp.PermissionManagement;

public class RoleResourcePermissionProviderKeyLookupService :
    IResourcePermissionProviderKeyLookupService,
    ITransientDependency
{
    public string Name => RoleResourcePermissionValueProvider.ProviderName;

    public ILocalizableString DisplayName { get; }

    protected IUserRoleFinder UserRoleFinder { get; }

    public RoleResourcePermissionProviderKeyLookupService(IUserRoleFinder userRoleFinder)
    {
        UserRoleFinder = Check.NotNull(userRoleFinder, nameof(userRoleFinder));
        DisplayName = LocalizableString.Create<IdentityResource>(
            nameof(RoleResourcePermissionProviderKeyLookupService)
        );
    }

    public virtual Task<bool> IsAvailableAsync()
    {
        return Task.FromResult(true);
    }

    public virtual async Task<List<ResourcePermissionProviderKeyInfo>> SearchAsync(
        string? filter = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var roles = await UserRoleFinder.SearchRoleAsync(filter, page);
        return roles
            .Select(role => new ResourcePermissionProviderKeyInfo(role.RoleName, role.RoleName))
            .ToList();
    }

    public virtual Task<List<ResourcePermissionProviderKeyInfo>> SearchAsync(
        string[] keys,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            (keys ?? Array.Empty<string>())
                .Select(key => new ResourcePermissionProviderKeyInfo(key, key))
                .ToList()
        );
    }
}
