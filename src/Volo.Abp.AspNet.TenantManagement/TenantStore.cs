using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Volo.Abp.TenantManagement;

public class TenantStore : ITenantStore, ITransientDependency
{
    protected ITenantRepository TenantRepository { get; }
    protected IObjectMapper<AbpTenantManagementDomainModule> ObjectMapper { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IDistributedCache<TenantConfigurationCacheItem> Cache { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public TenantStore(
        ITenantRepository tenantRepository,
        IObjectMapper<AbpTenantManagementDomainModule> objectMapper,
        ICurrentTenant currentTenant,
        IDistributedCache<TenantConfigurationCacheItem> cache,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        TenantRepository = Check.NotNull(tenantRepository, nameof(tenantRepository));
        ObjectMapper = Check.NotNull(objectMapper, nameof(objectMapper));
        CurrentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        Cache = Check.NotNull(cache, nameof(cache));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task<TenantConfiguration?> FindAsync(string normalizedName)
    {
        var cacheItem = await GetCacheItemAsync(null, normalizedName);
        return cacheItem.Value;
    }

    public virtual async Task<TenantConfiguration?> FindAsync(Guid id)
    {
        var cacheItem = await GetCacheItemAsync(id, null);
        return cacheItem.Value;
    }

    public virtual TenantConfiguration? Find(string normalizedName)
    {
        return AsyncHelper.RunSync(() => FindAsync(normalizedName));
    }

    public virtual TenantConfiguration? Find(Guid id)
    {
        return AsyncHelper.RunSync(() => FindAsync(id));
    }

    public virtual async Task<IReadOnlyList<TenantConfiguration>> GetListAsync(
        bool includeDetails = false
    )
    {
        var tenants = await WithUnitOfWorkAsync(async () =>
        {
            var list = await TenantRepository.GetListAsync(includeDetails: includeDetails);
            return list;
        });

        return ObjectMapper.Map<List<Tenant>, List<TenantConfiguration>>(tenants);
    }

    protected virtual async Task<TenantConfigurationCacheItem> GetCacheItemAsync(
        Guid? id,
        string? normalizedName,
        CancellationToken cancellationToken = default
    )
    {
        var cacheKey = CalculateCacheKey(id, normalizedName);
        var cacheItem = await Cache.GetAsync(
            cacheKey,
            considerUow: true,
            token: cancellationToken
        );
        if (cacheItem?.Value != null)
        {
            return cacheItem;
        }

        if (id.HasValue)
        {
            using (CurrentTenant.Change(null))
            {
                var tenant = await WithUnitOfWorkAsync(async () =>
                {
                    return await TenantRepository.FindAsync(
                        id.Value,
                        includeDetails: true,
                        cancellationToken: cancellationToken
                    );
                });
                return await SetCacheAsync(cacheKey, tenant, cancellationToken);
            }
        }

        if (!string.IsNullOrWhiteSpace(normalizedName))
        {
            using (CurrentTenant.Change(null))
            {
                var tenant = await WithUnitOfWorkAsync(async () =>
                {
                    return await TenantRepository.FindByNameAsync(
                        normalizedName!,
                        includeDetails: true,
                        cancellationToken: cancellationToken
                    );
                });
                return await SetCacheAsync(cacheKey, tenant, cancellationToken);
            }
        }

        throw new AbpException("Both id and normalizedName can't be invalid.");
    }

    protected virtual async Task<TenantConfigurationCacheItem> SetCacheAsync(
        string cacheKey,
        Tenant? tenant,
        CancellationToken cancellationToken = default
    )
    {
        var cacheItem = tenant != null
            ? new TenantConfigurationCacheItem(
                ObjectMapper.Map<Tenant, TenantConfiguration>(tenant)
            )
            : new TenantConfigurationCacheItem(null);

        await Cache.SetAsync(
            cacheKey,
            cacheItem,
            considerUow: true,
            token: cancellationToken
        );

        return cacheItem;
    }

    protected virtual string CalculateCacheKey(Guid? id, string? normalizedName)
    {
        return TenantConfigurationCacheItem.CalculateCacheKey(id, normalizedName);
    }

    protected virtual async Task<T> WithUnitOfWorkAsync<T>(Func<Task<T>> action)
    {
        using (
            var uow = UnitOfWorkManager.Begin(
                new AbpUnitOfWorkOptions { IsTransactional = false },
                requiresNew: true
            )
        )
        {
            var result = await action();
            await uow.CompleteAsync();
            return result;
        }
    }
}
