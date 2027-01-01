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
    protected IResourcePermissionManager ResourcePermissionManager { get; }
    protected IPermissionChecker PermissionChecker { get; }

    public PermissionAppService(
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IResourcePermissionManager resourcePermissionManager,
        IPermissionChecker permissionChecker
    )
    {
        PermissionDefinitionManager = permissionDefinitionManager;
        PermissionGrantRepository = permissionGrantRepository;
        ResourcePermissionManager = resourcePermissionManager;
        PermissionChecker = permissionChecker;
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

    public virtual async Task<GetResourceProviderListResultDto> GetResourceProviderKeyLookupServicesAsync(
        string resourceName
    )
    {
        var result = new GetResourceProviderListResultDto
        {
            Providers = new List<ResourceProviderDto>()
        };

        var resourcePermissions = await ResourcePermissionManager.GetAvailablePermissionsAsync(
            resourceName
        );
        if (!resourcePermissions.Any() ||
            !(await GetGrantedManagementPermissionsAsync(resourcePermissions)).Any())
        {
            return result;
        }

        var lookupServices = await ResourcePermissionManager.GetProviderKeyLookupServicesAsync();
        result.Providers = lookupServices
            .Select(service => new ResourceProviderDto
            {
                Name = service.Name,
                DisplayName = Localize(service.DisplayName)
            })
            .ToList();
        return result;
    }

    public virtual async Task<SearchProviderKeyListResultDto> SearchResourceProviderKeyAsync(
        string resourceName,
        string serviceName,
        string filter,
        int page
    )
    {
        var result = new SearchProviderKeyListResultDto
        {
            Keys = new List<SearchProviderKeyInfo>()
        };

        var resourcePermissions = await ResourcePermissionManager.GetAvailablePermissionsAsync(
            resourceName
        );
        if (!resourcePermissions.Any() ||
            !(await GetGrantedManagementPermissionsAsync(resourcePermissions)).Any())
        {
            return result;
        }

        var lookupService = await ResourcePermissionManager.GetProviderKeyLookupServiceAsync(
            serviceName
        );
        var keys = await lookupService.SearchAsync(filter, page);
        result.Keys = keys
            .Select(key => new SearchProviderKeyInfo
            {
                ProviderKey = key.ProviderKey,
                ProviderDisplayName = key.ProviderDisplayName
            })
            .ToList();
        return result;
    }

    public virtual async Task<GetResourcePermissionDefinitionListResultDto> GetResourceDefinitionsAsync(
        string resourceName
    )
    {
        var result = new GetResourcePermissionDefinitionListResultDto
        {
            Permissions = new List<ResourcePermissionDefinitionDto>()
        };

        var resourcePermissions = await ResourcePermissionManager.GetAvailablePermissionsAsync(
            resourceName
        );
        var grantedManagementPermissions = await GetGrantedManagementPermissionsAsync(
            resourcePermissions
        );
        foreach (var resourcePermission in resourcePermissions)
        {
            if (!grantedManagementPermissions.Contains(resourcePermission.ManagementPermissionName!))
            {
                continue;
            }

            result.Permissions.Add(new ResourcePermissionDefinitionDto
            {
                Name = resourcePermission.Name,
                DisplayName = Localize(resourcePermission.DisplayName),
                AllowedProviders = resourcePermission.Providers.ToList()
            });
        }

        return result;
    }

    public virtual async Task<GetResourcePermissionListResultDto> GetResourceAsync(
        string resourceName,
        string resourceKey
    )
    {
        var result = new GetResourcePermissionListResultDto
        {
            Permissions = new List<ResourcePermissionGrantInfoDto>()
        };

        var resourcePermissions = await ResourcePermissionManager.GetAvailablePermissionsAsync(
            resourceName
        );
        var resourcePermissionGrants = await ResourcePermissionManager.GetAllGroupAsync(
            resourceName,
            resourceKey
        );
        var grantedManagementPermissions = await GetGrantedManagementPermissionsAsync(
            resourcePermissions
        );

        foreach (var resourcePermissionGrant in resourcePermissionGrants)
        {
            var grantInfo = new ResourcePermissionGrantInfoDto
            {
                ProviderName = resourcePermissionGrant.ProviderName,
                ProviderKey = resourcePermissionGrant.ProviderKey,
                ProviderDisplayName = resourcePermissionGrant.ProviderDisplayName,
                ProviderNameDisplayName = resourcePermissionGrant.ProviderNameDisplayName != null
                    ? Localize(resourcePermissionGrant.ProviderNameDisplayName)
                    : null,
                Permissions = new List<GrantedResourcePermissionDto>()
            };

            foreach (var permissionName in resourcePermissionGrant.Permissions)
            {
                var resourcePermission = resourcePermissions.FirstOrDefault(x =>
                    x.Name == permissionName
                );
                if (resourcePermission == null ||
                    !grantedManagementPermissions.Contains(
                        resourcePermission.ManagementPermissionName!
                    ))
                {
                    continue;
                }

                grantInfo.Permissions.Add(new GrantedResourcePermissionDto
                {
                    Name = permissionName,
                    DisplayName = Localize(resourcePermission.DisplayName)
                });
            }

            if (grantInfo.Permissions.Any())
            {
                result.Permissions.Add(grantInfo);
            }
        }

        return result;
    }

    public virtual async Task<GetResourcePermissionWithProviderListResultDto> GetResourceByProviderAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey
    )
    {
        var result = new GetResourcePermissionWithProviderListResultDto
        {
            Permissions = new List<ResourcePermissionWithProdiverGrantInfoDto>()
        };

        var resourcePermissions = (await ResourcePermissionManager.GetAvailablePermissionsAsync(
                resourceName
            ))
            .Where(x => !x.Providers.Any() || x.Providers.Contains(providerName))
            .ToList();
        var resourcePermissionGrants = await ResourcePermissionManager.GetAllAsync(
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );
        var grantedManagementPermissions = await GetGrantedManagementPermissionsAsync(
            resourcePermissions
        );

        foreach (var resourcePermissionGrant in resourcePermissionGrants)
        {
            var resourcePermission = resourcePermissions.FirstOrDefault(x =>
                x.Name == resourcePermissionGrant.Name
            );
            if (resourcePermission == null ||
                !grantedManagementPermissions.Contains(resourcePermission.ManagementPermissionName!))
            {
                continue;
            }

            result.Permissions.Add(new ResourcePermissionWithProdiverGrantInfoDto
            {
                Name = resourcePermissionGrant.Name,
                DisplayName = Localize(resourcePermission.DisplayName),
                Providers = resourcePermissionGrant.Providers.Select(x => x.Name).ToList(),
                IsGranted = resourcePermissionGrant.IsGranted
            });
        }

        return result;
    }

    public virtual async Task UpdateResourceAsync(
        string resourceName,
        string resourceKey,
        UpdateResourcePermissionsDto input
    )
    {
        Check.NotNull(input, nameof(input));

        var resourcePermissions = (await ResourcePermissionManager.GetAvailablePermissionsAsync(
                resourceName
            ))
            .Where(x => !x.Providers.Any() || x.Providers.Contains(input.ProviderName))
            .ToList();
        var grantedManagementPermissions = await GetGrantedManagementPermissionsAsync(
            resourcePermissions
        );
        var requestedPermissions = input.Permissions ?? new List<string>();

        foreach (var resourcePermission in resourcePermissions)
        {
            if (!grantedManagementPermissions.Contains(resourcePermission.ManagementPermissionName!))
            {
                continue;
            }

            var isGranted = requestedPermissions.Contains(resourcePermission.Name);
            await ResourcePermissionManager.SetAsync(
                resourcePermission.Name,
                resourceName,
                resourceKey,
                input.ProviderName,
                input.ProviderKey,
                isGranted
            );
        }
    }

    public virtual async Task DeleteResourceAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey
    )
    {
        var resourcePermissions = await ResourcePermissionManager.GetAvailablePermissionsAsync(
            resourceName
        );
        var grantedManagementPermissions = await GetGrantedManagementPermissionsAsync(
            resourcePermissions
        );

        foreach (var resourcePermission in resourcePermissions)
        {
            if (!grantedManagementPermissions.Contains(resourcePermission.ManagementPermissionName!))
            {
                continue;
            }

            await ResourcePermissionManager.DeleteAsync(
                resourcePermission.Name,
                resourceName,
                resourceKey,
                providerName,
                providerKey
            );
        }
    }

    protected virtual async Task<HashSet<string>> GetGrantedManagementPermissionsAsync(
        IEnumerable<PermissionDefinition> resourcePermissions)
    {
        var names = resourcePermissions
            .Select(permission => permission.ManagementPermissionName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (names.Length == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var grantResult = await PermissionChecker.IsGrantedAsync(names);
        return new HashSet<string>(
            grantResult.Result
                .Where(x => x.Value == PermissionGrantResult.Granted)
                .Select(x => x.Key),
            StringComparer.Ordinal
        );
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
