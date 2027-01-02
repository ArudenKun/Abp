using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheInvalidationHandler<TEntity> :
    ILocalEventHandler<EntityChangedEventData<TEntity>>
    where TEntity : class, IEntity
{
    private readonly AutoCacheInvalidator _invalidator;
    private readonly ILogger<AutoCacheInvalidationHandler<TEntity>> _logger;

    public AutoCacheInvalidationHandler(
        AutoCacheInvalidator invalidator,
        ILogger<AutoCacheInvalidationHandler<TEntity>> logger
    )
    {
        _invalidator = Check.NotNull(invalidator, nameof(invalidator));
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public virtual async Task HandleEventAsync(EntityChangedEventData<TEntity> eventData)
    {
        if (eventData == null)
        {
            return;
        }

        try
        {
            var entityType = typeof(TEntity);
            var entity = eventData.Entity;
            var isMultiTenant = typeof(IMultiTenant).IsAssignableFrom(entityType);
            var tenantId = isMultiTenant
                ? (entity as IMultiTenant)?.TenantId
                : null;
            var allTenants = !isMultiTenant;

            string? entityKey = null;
            if (entity != null)
            {
                var keys = entity.GetKeys();
                entityKey = AutoCacheKeyHelper.CreateEntityKey(keys);
            }

            await _invalidator
                .InvalidateAsync(
                    entityType,
                    tenantId,
                    allTenants,
                    entityKey,
                    allBuckets: entityKey == null
                )
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Error occurred while invalidating method cache for entity type {EntityType}.",
                typeof(TEntity).FullName
            );
        }
    }
}
