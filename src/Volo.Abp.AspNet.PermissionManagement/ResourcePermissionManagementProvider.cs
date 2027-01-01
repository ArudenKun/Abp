using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.PermissionManagement;

public abstract class ResourcePermissionManagementProvider : IResourcePermissionManagementProvider
{
    public abstract string Name { get; }

    protected IResourcePermissionGrantRepository ResourcePermissionGrantRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }

    protected ResourcePermissionManagementProvider(
        IResourcePermissionGrantRepository resourcePermissionGrantRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant)
    {
        ResourcePermissionGrantRepository = Check.NotNull(
            resourcePermissionGrantRepository,
            nameof(resourcePermissionGrantRepository)
        );
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        CurrentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
    }

    public virtual Task<bool> IsAvailableAsync()
    {
        return Task.FromResult(true);
    }

    public virtual async Task<ResourcePermissionValueProviderGrantInfo> CheckAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var result = await CheckAsync(
            new[] { name },
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );
        return result.Result.First().Value;
    }

    public virtual async Task<MultipleResourcePermissionValueProviderGrantInfo> CheckAsync(
        string[] names,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey)
    {
        var result = new MultipleResourcePermissionValueProviderGrantInfo(names);
        if (providerName != Name)
        {
            return result;
        }

        var grants = await ResourcePermissionGrantRepository.GetListAsync(
            names,
            resourceName,
            resourceKey,
            providerName,
            providerKey
        );

        foreach (var permissionName in names)
        {
            var isGranted = grants.Any(x => x.Name == permissionName);
            result.Result[permissionName] =
                new ResourcePermissionValueProviderGrantInfo(isGranted, providerKey);
        }

        return result;
    }

    public virtual Task SetAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerKey,
        bool isGranted)
    {
        return isGranted
            ? GrantAsync(name, resourceName, resourceKey, providerKey)
            : RevokeAsync(name, resourceName, resourceKey, providerKey);
    }

    protected virtual async Task GrantAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerKey)
    {
        var grant = await ResourcePermissionGrantRepository.FindAsync(
            name,
            resourceName,
            resourceKey,
            Name,
            providerKey
        );
        if (grant != null)
        {
            return;
        }

        grant = new ResourcePermissionGrant(
            GuidGenerator.Create(),
            name,
            resourceName,
            resourceKey,
            Name,
            providerKey,
            CurrentTenant.Id
        );
        await ResourcePermissionGrantRepository.InsertAsync(grant, autoSave: true);
    }

    protected virtual async Task RevokeAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerKey)
    {
        var grants = await ResourcePermissionGrantRepository.GetListAsync(
            new[] { name },
            resourceName,
            resourceKey,
            Name,
            providerKey
        );
        foreach (var grant in grants)
        {
            await ResourcePermissionGrantRepository.DeleteAsync(grant, autoSave: true);
        }
    }
}
