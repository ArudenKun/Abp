using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;

namespace Volo.Abp.PermissionManagement;

[Dependency(ReplaceServices = true)]
public class ResourcePermissionStore : IResourcePermissionStore, ITransientDependency
{
    public ILogger<ResourcePermissionStore> Logger { get; set; }

    protected IResourcePermissionGrantRepository ResourcePermissionGrantRepository { get; }
    protected IPermissionDefinitionManager PermissionDefinitionManager { get; }
    protected IDistributedCache<ResourcePermissionGrantCacheItem> Cache { get; }

    public ResourcePermissionStore(
        IResourcePermissionGrantRepository resourcePermissionGrantRepository,
        IDistributedCache<ResourcePermissionGrantCacheItem> cache,
        IPermissionDefinitionManager permissionDefinitionManager)
    {
        ResourcePermissionGrantRepository = Check.NotNull(
            resourcePermissionGrantRepository,
            nameof(resourcePermissionGrantRepository)
        );
        Cache = Check.NotNull(cache, nameof(cache));
        PermissionDefinitionManager = Check.NotNull(
            permissionDefinitionManager,
            nameof(permissionDefinitionManager)
        );
        Logger = NullLogger<ResourcePermissionStore>.Instance;
    }

    public virtual async Task<bool> IsGrantedAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        return (await GetCacheItemAsync(
            name,
            resourceName,
            resourceKey,
            providerName,
            providerKey
        )).IsGranted;
    }

    protected virtual async Task<ResourcePermissionGrantCacheItem> GetCacheItemAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var cacheKey = CalculateCacheKey(
            name,
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );

        Logger.LogDebug("ResourcePermissionStore.GetCacheItemAsync: {CacheKey}", cacheKey);

        var cacheItem = await Cache.GetAsync(cacheKey);
        if (cacheItem != null)
        {
            Logger.LogDebug("Found in the cache: {CacheKey}", cacheKey);
            return cacheItem;
        }

        Logger.LogDebug("Not found in the cache: {CacheKey}", cacheKey);

        cacheItem = new ResourcePermissionGrantCacheItem(false);
        await SetCacheItemsAsync(
            resourceName,
            resourceKey,
            providerName,
            providerKey,
            name,
            cacheItem
        );
        return cacheItem;
    }

    protected virtual async Task SetCacheItemsAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey,
        string currentName,
        ResourcePermissionGrantCacheItem currentCacheItem)
    {
        var permissions = await PermissionDefinitionManager.GetResourcePermissionsAsync();
        var grantedPermissionsHashSet = new HashSet<string>(
            (await ResourcePermissionGrantRepository.GetListAsync(
                resourceName,
                resourceKey,
                providerName,
                providerKey
            )).Select(p => p.Name),
            StringComparer.Ordinal
        );

        var cacheItems =
            new List<KeyValuePair<string, ResourcePermissionGrantCacheItem>>();

        foreach (var permission in permissions)
        {
            if (!string.Equals(permission.ResourceName, resourceName, StringComparison.Ordinal))
            {
                continue;
            }

            var isGranted = grantedPermissionsHashSet.Contains(permission.Name);
            cacheItems.Add(
                new KeyValuePair<string, ResourcePermissionGrantCacheItem>(
                    CalculateCacheKey(
                        permission.Name,
                        resourceName,
                        resourceKey,
                        providerName,
                        providerKey
                    ),
                    new ResourcePermissionGrantCacheItem(isGranted)
                )
            );

            if (permission.Name == currentName)
            {
                currentCacheItem.IsGranted = isGranted;
            }
        }

        await Cache.SetManyAsync(cacheItems);
    }

    public virtual async Task<MultiplePermissionGrantResult> IsGrantedAsync(
        string[] names,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        Check.NotNullOrEmpty(names, nameof(names));

        if (names.Length == 1)
        {
            var name = names.First();
            var result = new MultiplePermissionGrantResult(
                names,
                PermissionGrantResult.Undefined
            );
            result.Result[name] = await IsGrantedAsync(
                name,
                resourceName,
                resourceKey,
                providerName,
                providerKey
            )
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Undefined;
            return result;
        }

        var cacheItems = await GetCacheItemsAsync(
            names,
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );
        var multipleResult = new MultiplePermissionGrantResult(
            names,
            PermissionGrantResult.Undefined
        );
        foreach (var item in cacheItems)
        {
            var permissionName = GetPermissionNameFromCacheKeyOrNull(item.Key);
            if (permissionName != null && item.Value != null && item.Value.IsGranted)
            {
                multipleResult.Result[permissionName] = PermissionGrantResult.Granted;
            }
        }

        return multipleResult;
    }

    protected virtual async Task<List<KeyValuePair<string, ResourcePermissionGrantCacheItem>>> GetCacheItemsAsync(
        string[] names,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var cacheKeys = names
            .Select(x => CalculateCacheKey(
                x,
                resourceName,
                resourceKey,
                providerName,
                providerKey
            ))
            .ToList();

        var cacheItems = (await Cache.GetManyAsync(cacheKeys)).ToList();
        if (cacheItems.All(x => x.Value != null))
        {
            return cacheItems
                .Select(x => new KeyValuePair<string, ResourcePermissionGrantCacheItem>(
                    x.Key,
                    x.Value!
                ))
                .ToList();
        }

        var notCacheKeys = cacheItems
            .Where(x => x.Value == null)
            .Select(x => x.Key)
            .ToList();

        var newCacheItems = await SetCacheItemsAsync(
            resourceName,
            resourceKey,
            providerName,
            providerKey,
            notCacheKeys
        );

        var result = new List<KeyValuePair<string, ResourcePermissionGrantCacheItem>>();
        foreach (var key in cacheKeys)
        {
            var cachedValue = newCacheItems
                .FirstOrDefault(x => x.Key == key)
                .Value;
            if (cachedValue == null)
            {
                cachedValue = cacheItems
                    .FirstOrDefault(x => x.Key == key)
                    .Value;
            }

            if (cachedValue != null)
            {
                result.Add(
                    new KeyValuePair<string, ResourcePermissionGrantCacheItem>(
                        key,
                        cachedValue
                    )
                );
            }
        }

        return result;
    }

    protected virtual async Task<List<KeyValuePair<string, ResourcePermissionGrantCacheItem>>> SetCacheItemsAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey,
        List<string> notCacheKeys)
    {
        var permissionNames = new HashSet<string>(
            notCacheKeys
                .Select(GetPermissionNameFromCacheKeyOrNull)
                .Where(x => x != null)!,
            StringComparer.Ordinal
        );

        var permissions = (await PermissionDefinitionManager.GetResourcePermissionsAsync())
            .Where(x =>
                x.ResourceName == resourceName && permissionNames.Contains(x.Name)
            )
            .ToList();

        var grantedPermissionsHashSet = new HashSet<string>(
            (await ResourcePermissionGrantRepository.GetListAsync(
                permissionNames.ToArray(),
                resourceName,
                resourceKey,
                providerName,
                providerKey
            )).Select(p => p.Name),
            StringComparer.Ordinal
        );

        var cacheItems =
            new List<KeyValuePair<string, ResourcePermissionGrantCacheItem>>();

        foreach (var permission in permissions)
        {
            var isGranted = grantedPermissionsHashSet.Contains(permission.Name);
            cacheItems.Add(
                new KeyValuePair<string, ResourcePermissionGrantCacheItem>(
                    CalculateCacheKey(
                        permission.Name,
                        resourceName,
                        resourceKey,
                        providerName,
                        providerKey
                    ),
                    new ResourcePermissionGrantCacheItem(isGranted)
                )
            );
        }

        await Cache.SetManyAsync(cacheItems);
        return cacheItems;
    }

    public virtual async Task<MultiplePermissionGrantResult> GetPermissionsAsync(
        string resourceName,
        string resourceKey)
    {
        var resourcePermissions = (await PermissionDefinitionManager.GetResourcePermissionsAsync())
            .Where(x => x.ResourceName == resourceName)
            .ToList();
        var permissionGrants = await ResourcePermissionGrantRepository.GetPermissionsAsync(
            resourceName,
            resourceKey
        );

        var result = new MultiplePermissionGrantResult(
            resourcePermissions.Select(x => x.Name).ToArray(),
            PermissionGrantResult.Undefined
        );
        foreach (var resourcePermission in resourcePermissions)
        {
            var isGranted = permissionGrants.Any(x =>
                string.Equals(x.Name, resourcePermission.Name, StringComparison.Ordinal)
            );
            result.Result[resourcePermission.Name] = isGranted
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Undefined;
        }

        return result;
    }

    public virtual async Task<string[]> GetGrantedPermissionsAsync(
        string resourceName,
        string resourceKey)
    {
        var resourcePermissions = new HashSet<string>(
            (await PermissionDefinitionManager.GetResourcePermissionsAsync())
                .Where(x => x.ResourceName == resourceName)
                .Select(x => x.Name),
            StringComparer.Ordinal
        );
        var grantedPermissions = await ResourcePermissionGrantRepository.GetPermissionsAsync(
            resourceName,
            resourceKey
        );

        return grantedPermissions
            .Where(x => resourcePermissions.Contains(x.Name))
            .Select(x => x.Name)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public virtual async Task<string[]> GetGrantedResourceKeysAsync(
        string resourceName,
        string name)
    {
        return (await ResourcePermissionGrantRepository.GetResourceKeys(resourceName, name))
            .Select(x => x.ResourceKey)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    protected virtual string? GetPermissionNameFromCacheKeyOrNull(string key)
    {
        return ResourcePermissionGrantCacheItem.GetPermissionNameFromCacheKeyOrNull(key);
    }

    protected virtual string CalculateCacheKey(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        return ResourcePermissionGrantCacheItem.CalculateCacheKey(
            name,
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );
    }
}
