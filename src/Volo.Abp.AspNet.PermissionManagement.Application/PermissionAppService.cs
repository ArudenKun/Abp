using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization.Permissions;

namespace Volo.Abp.PermissionManagement;

[Authorize("AbpIdentity.Roles.ManagePermissions")]
public class PermissionAppService : ApplicationService, IPermissionAppService
{
    protected IPermissionDefinitionManager PermissionDefinitionManager { get; }
    protected IPermissionGrantRepository PermissionGrantRepository { get; }

    public PermissionAppService(
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionGrantRepository permissionGrantRepository
    )
    {
        PermissionDefinitionManager = permissionDefinitionManager;
        PermissionGrantRepository = permissionGrantRepository;
    }

    public virtual async Task<GetPermissionListResultDto> GetAsync(
        string providerName,
        string providerKey
    )
    {
        var groups = await PermissionDefinitionManager.GetGroupsAsync();
        var grants = await PermissionGrantRepository.GetListAsync(providerName, providerKey);
        var grantedNames = new HashSet<string>(
            grants.Select(grant => grant.Name),
            StringComparer.Ordinal
        );

        var result = new GetPermissionListResultDto
        {
            Groups = groups
                .Where(group => group.Permissions.Count > 0)
                .Select(group => MapGroup(group, providerName, providerKey, grantedNames))
                .ToList()
        };

        return result;
    }

    public virtual async Task<GetPermissionListResultDto> GetByGroupAsync(
        string groupName,
        string providerName,
        string providerKey
    )
    {
        var groups = await PermissionDefinitionManager.GetGroupsAsync();
        var group = groups.FirstOrDefault(g =>
            string.Equals(g.Name, groupName, StringComparison.OrdinalIgnoreCase)
        );
        if (group == null)
        {
            return new GetPermissionListResultDto();
        }

        var grants = await PermissionGrantRepository.GetListAsync(providerName, providerKey);
        var grantedNames = new HashSet<string>(
            grants.Select(grant => grant.Name),
            StringComparer.Ordinal
        );

        return new GetPermissionListResultDto
        {
            Groups = new List<PermissionGroupDto>
            {
                MapGroup(group, providerName, providerKey, grantedNames)
            }
        };
    }

    public virtual async Task UpdateAsync(
        string providerName,
        string providerKey,
        UpdatePermissionsDto input
    )
    {
        var permissions = input?.Permissions ?? Array.Empty<UpdatePermissionDto>();
        if (permissions.Length == 0)
        {
            return;
        }

        var existingGrants = await PermissionGrantRepository.GetListAsync(providerName, providerKey);

        foreach (var permission in permissions)
        {
            if (string.IsNullOrWhiteSpace(permission.Name))
            {
                continue;
            }

            var existing = existingGrants.FirstOrDefault(grant =>
                string.Equals(grant.Name, permission.Name, StringComparison.Ordinal)
            );

            if (permission.IsGranted)
            {
                if (existing == null)
                {
                    await PermissionGrantRepository.InsertAsync(
                        new PermissionGrant(
                            GuidGenerator.Create(),
                            permission.Name,
                            providerName,
                            providerKey,
                            CurrentTenant.Id
                        )
                    );
                }
            }
            else if (existing != null)
            {
                await PermissionGrantRepository.DeleteAsync(existing);
            }
        }
    }

    public virtual Task<GetResourceProviderListResultDto> GetResourceProviderKeyLookupServicesAsync(
        string resourceName
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task<SearchProviderKeyListResultDto> SearchResourceProviderKeyAsync(
        string resourceName,
        string serviceName,
        string filter,
        int page
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task<GetResourcePermissionDefinitionListResultDto> GetResourceDefinitionsAsync(
        string resourceName
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task<GetResourcePermissionListResultDto> GetResourceAsync(
        string resourceName,
        string resourceKey
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task<GetResourcePermissionWithProviderListResultDto> GetResourceByProviderAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task UpdateResourceAsync(
        string resourceName,
        string resourceKey,
        UpdateResourcePermissionsDto input
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    public virtual Task DeleteResourceAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey
    )
    {
        throw new NotSupportedException("Resource permissions are not supported by this integration.");
    }

    protected virtual PermissionGroupDto MapGroup(
        PermissionGroupDefinition group,
        string providerName,
        string providerKey,
        HashSet<string> grantedNames
    )
    {
        var permissions = new List<PermissionGrantInfoDto>();
        foreach (var permission in group.GetPermissionsWithChildren())
        {
            var isGranted = grantedNames.Contains(permission.Name);
            permissions.Add(new PermissionGrantInfoDto
            {
                Name = permission.Name,
                DisplayName = Localize(permission.DisplayName),
                ParentName = permission.Parent?.Name,
                IsGranted = isGranted,
                AllowedProviders = permission.Providers.ToList(),
                GrantedProviders = isGranted
                    ? new List<ProviderInfoDto>
                    {
                        new ProviderInfoDto
                        {
                            ProviderName = providerName,
                            ProviderKey = providerKey
                        }
                    }
                    : new List<ProviderInfoDto>(),
                IsEditable = true
            });
        }

        return new PermissionGroupDto
        {
            Name = group.Name,
            DisplayName = Localize(group.DisplayName),
            Permissions = permissions
        };
    }

    protected virtual string Localize(Volo.Abp.Localization.ILocalizableString localizableString)
    {
        try
        {
            return localizableString.Localize(StringLocalizerFactory).Value;
        }
        catch
        {
            return localizableString.ToString() ?? string.Empty;
        }
    }
}
