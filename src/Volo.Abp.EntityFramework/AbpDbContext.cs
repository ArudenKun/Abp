using System;
using System.Collections.Concurrent;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using EntityFramework.DynamicFilters;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EntityFramework.DataFilters;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace Volo.Abp.EntityFramework;

/// <summary>
/// Base <see cref="DbContext"/> for Entity Framework 6 with automatic ABP audit property setting,
/// soft-delete handling, GUID primary key generation, and dynamic data filters.
/// </summary>
public abstract class AbpDbContext<TDbContext> : DbContext, ITransientDependency, IAbpDataFilterContext, IAbpBulkDbContext
    where TDbContext : DbContext
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo?> ExtraPropertiesJsonProperties = new();
    private readonly BulkOperationQueue _bulkOperationQueue = new();

    public const string DefaultExtraPropertiesJsonPropertyName = "ExtraPropertiesJson";

    public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

    /// <summary>
    /// Name of the nullable string property used to persist <see cref="IHasExtraProperties.ExtraProperties"/>
    /// as JSON on EF6 entities. Entities without this property keep extra properties in memory only.
    /// </summary>
    protected virtual string ExtraPropertiesJsonPropertyName => DefaultExtraPropertiesJsonPropertyName;

    protected ICurrentTenant? CurrentTenant => LazyServiceProvider?.LazyGetService<ICurrentTenant>();

    protected Guid? CurrentTenantId => CurrentTenant?.Id;

    Guid? IAbpDataFilterContext.CurrentTenantId => CurrentTenantId;

    protected IAuditPropertySetter? AuditPropertySetter => LazyServiceProvider?.LazyGetService<IAuditPropertySetter>();

    protected IGuidGenerator? GuidGenerator => LazyServiceProvider?.LazyGetService<IGuidGenerator>();

    protected IClock? Clock => LazyServiceProvider?.LazyGetService<IClock>();

    protected IDataFilter? DataFilter => LazyServiceProvider?.LazyGetService<IDataFilter>();

    protected IEntityChangeEventHelper? EntityChangeEventHelper =>
        LazyServiceProvider?.LazyGetService<IEntityChangeEventHelper>();

    protected IAuditingManager? AuditingManager =>
        LazyServiceProvider?.LazyGetService<IAuditingManager>();

    public virtual bool IsDataFilterEnabled<TFilter>()
        where TFilter : class
    {
        return DataFilter?.IsEnabled<TFilter>() ?? true;
    }

    protected AbpDbContext()
    {
    }

    protected AbpDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }

    protected AbpDbContext(DbConnection existingConnection, bool contextOwnsConnection)
        : base(existingConnection, contextOwnsConnection)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureDataFilters(modelBuilder);
        ConfigureConcurrencyCheck(modelBuilder);
    }

    protected virtual void ConfigureConcurrencyCheck(DbModelBuilder modelBuilder)
    {
        modelBuilder.Conventions.Add(new AbpConcurrencyStampConvention());
    }

    protected virtual void ConfigureDataFilters(DbModelBuilder modelBuilder)
    {
        modelBuilder.Conventions.Add(new AbpDataFilterStoreModelConvention());

        modelBuilder.Filter(
            AbpDataFilterNames.SoftDelete,
            (ISoftDelete entity) => entity.IsDeleted,
            false
        );
        AbpDataFilterModelBuilderExtensions.EnableDataFilter<ISoftDelete>(
            modelBuilder,
            AbpDataFilterNames.SoftDelete
        );

        modelBuilder.Filter(
            AbpDataFilterNames.MultiTenant,
            (IMultiTenant entity, Guid? tenantId) => entity.TenantId == tenantId,
            (DbContext context) => (context as IAbpDataFilterContext)?.CurrentTenantId
        );
        AbpDataFilterModelBuilderExtensions.EnableDataFilter<IMultiTenant>(
            modelBuilder,
            AbpDataFilterNames.MultiTenant
        );
    }

    public override int SaveChanges()
    {
        ApplyAbpConcepts();
        int affected;
        try
        {
            affected = base.SaveChanges();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new AbpDbConcurrencyException(exception.Message, exception);
        }

        if (_bulkOperationQueue.HasItems)
        {
            affected += _bulkOperationQueue.Flush(this, null);
        }

        return affected;
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        ApplyAbpConcepts();
        int affected;
        try
        {
            affected = await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new AbpDbConcurrencyException(exception.Message, exception);
        }

        if (_bulkOperationQueue.HasItems)
        {
            affected += await _bulkOperationQueue
                .FlushAsync(this, null, cancellationToken)
                .ConfigureAwait(false);
        }

        return affected;
    }

    protected virtual void ApplyAbpConcepts()
    {
        SyncExtraProperties();

        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            var originalState = entry.State;
            switch (originalState)
            {
                case EntityState.Added:
                    ApplyAbpConceptsForAddedEntity(entry);
                    break;
                case EntityState.Modified:
                    ApplyAbpConceptsForModifiedEntity(entry);
                    break;
                case EntityState.Deleted:
                    ApplyAbpConceptsForDeletedEntity(entry);
                    break;
            }

            ApplyAbpConceptsForConcurrencyStamp(entry);
            PublishAbpEntityChangeEvent(entry, originalState);
            AddEntityChangeToAuditLog(entry, originalState);
        }
    }

    protected virtual void AddEntityChangeToAuditLog(DbEntityEntry entry, EntityState originalState)
    {
        if (!(entry.Entity is IEntity))
        {
            return;
        }

        var auditLog = AuditingManager?.Current?.Log;
        if (auditLog == null)
        {
            return;
        }

        var entityType = entry.Entity.GetType();
        if (Attribute.IsDefined(entityType, typeof(DisableAuditingAttribute), true))
        {
            return;
        }

        EntityChangeType changeType;
        DbPropertyValues values;
        DbPropertyValues? originalValues = null;

        switch (originalState)
        {
            case EntityState.Added:
                changeType = EntityChangeType.Created;
                values = entry.CurrentValues;
                break;
            case EntityState.Deleted:
                changeType = EntityChangeType.Deleted;
                values = entry.OriginalValues;
                break;
            case EntityState.Modified:
                if (entry.Entity is ISoftDelete softDelete && softDelete.IsDeleted)
                {
                    changeType = EntityChangeType.Deleted;
                    values = entry.OriginalValues;
                }
                else
                {
                    changeType = EntityChangeType.Updated;
                    values = entry.CurrentValues;
                    originalValues = entry.OriginalValues;
                }
                break;
            default:
                return;
        }

        var change = new EntityChangeInfo
        {
            ChangeTime = Clock?.Now ?? DateTime.Now,
            ChangeType = changeType,
            EntityId = GetEntityId(entry.Entity),
            EntityTypeFullName = entityType.FullName,
            EntityTenantId = (entry.Entity as IMultiTenant)?.TenantId,
            PropertyChanges = new System.Collections.Generic.List<EntityPropertyChangeInfo>()
        };

        foreach (var propertyName in values.PropertyNames)
        {
            if (IsIgnoredAuditProperty(entityType, propertyName))
            {
                continue;
            }

            var originalValue = originalValues != null ? originalValues[propertyName] : null;
            var currentValue = originalState == EntityState.Deleted ? null : values[propertyName];

            if (originalState == EntityState.Modified &&
                Equals(originalValue, currentValue))
            {
                continue;
            }

            var property = entityType.GetProperty(propertyName);
            change.PropertyChanges.Add(
                new EntityPropertyChangeInfo
                {
                    PropertyName = propertyName,
                    PropertyTypeFullName = property?.PropertyType.FullName ?? string.Empty,
                    OriginalValue = originalValue?.ToString(),
                    NewValue = currentValue?.ToString()
                }
            );
        }

        auditLog.EntityChanges.Add(change);
    }

    protected virtual string GetEntityId(object entity)
    {
        var idProperty = entity.GetType().GetProperty("Id");
        return idProperty?.GetValue(entity)?.ToString() ?? string.Empty;
    }

    protected virtual bool IsIgnoredAuditProperty(Type entityType, string propertyName)
    {
        var property = entityType.GetProperty(propertyName);
        if (property != null &&
            Attribute.IsDefined(property, typeof(DisableAuditingAttribute), true))
        {
            return true;
        }

        return propertyName.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0 ||
               propertyName.IndexOf("securitystamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
               propertyName.IndexOf("concurrencystamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
               propertyName.IndexOf("secret", StringComparison.OrdinalIgnoreCase) >= 0 ||
               propertyName.IndexOf("token", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    protected virtual void SyncExtraProperties()
    {
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is not IHasExtraProperties entity)
            {
                continue;
            }

            if (entry.State == EntityState.Deleted || entry.State == EntityState.Detached)
            {
                continue;
            }

            var property = GetExtraPropertiesJsonProperty(entry.Entity.GetType());
            if (property == null)
            {
                continue;
            }

            var json = ExtraPropertiesJsonHelper.Serialize(entity);
            var dbProperty = entry.Property(property.Name);

            if (entry.State == EntityState.Added)
            {
                dbProperty.CurrentValue = SetNormalizedExtraPropertiesJson(entry.Entity, property, entity, json);
                continue;
            }

            var originalJson = dbProperty.OriginalValue as string;
            if (!string.Equals(originalJson, json, StringComparison.Ordinal))
            {
                dbProperty.CurrentValue = SetNormalizedExtraPropertiesJson(entry.Entity, property, entity, json);
                dbProperty.IsModified = true;
            }
        }
    }

    private static string SetNormalizedExtraPropertiesJson(
        object target,
        PropertyInfo property,
        IHasExtraProperties entity,
        string json
    )
    {
        property.SetValue(target, json);

        // Property setters hydrate extra properties from JSON and may add configured
        // extension defaults, so serialize once more to persist the normalized value.
        var normalizedJson = ExtraPropertiesJsonHelper.Serialize(entity);
        if (!string.Equals(json, normalizedJson, StringComparison.Ordinal))
        {
            property.SetValue(target, normalizedJson);
            normalizedJson = ExtraPropertiesJsonHelper.Serialize(entity);
        }

        return normalizedJson ?? "{}";
    }

    protected virtual PropertyInfo? GetExtraPropertiesJsonProperty(Type entityType)
    {
        return ExtraPropertiesJsonProperties.GetOrAdd(
            entityType,
            type =>
            {
                var property = type.GetProperty(
                    ExtraPropertiesJsonPropertyName,
                    BindingFlags.Instance | BindingFlags.Public
                );
                return property != null &&
                       property.PropertyType == typeof(string) &&
                       property.CanRead &&
                       property.CanWrite
                    ? property
                    : null;
            }
        );
    }

    protected virtual void PublishAbpEntityChangeEvent(
        DbEntityEntry entry,
        EntityState originalState)
    {
        if (!(entry.Entity is IEntity))
        {
            return;
        }

        var entityChangeEventHelper = EntityChangeEventHelper;
        if (entityChangeEventHelper == null)
        {
            return;
        }

        switch (originalState)
        {
            case EntityState.Added:
                entityChangeEventHelper.PublishEntityCreatedEvent(entry.Entity);
                break;
            case EntityState.Modified:
                if (entry.Entity is ISoftDelete softDelete && softDelete.IsDeleted)
                {
                    entityChangeEventHelper.PublishEntityDeletedEvent(entry.Entity);
                }
                else
                {
                    entityChangeEventHelper.PublishEntityUpdatedEvent(entry.Entity);
                }
                break;
            case EntityState.Deleted:
                entityChangeEventHelper.PublishEntityDeletedEvent(entry.Entity);
                break;
        }
    }

    protected virtual void ApplyAbpConceptsForConcurrencyStamp(DbEntityEntry entry)
    {
        if (entry.Entity is not IHasConcurrencyStamp entity)
        {
            return;
        }

        if (entry.State == EntityState.Added)
        {
            if (string.IsNullOrWhiteSpace(entity.ConcurrencyStamp))
            {
                entity.ConcurrencyStamp = CreateConcurrencyStamp();
            }
        }
        else if (entry.State == EntityState.Modified)
        {
            entity.ConcurrencyStamp = CreateConcurrencyStamp();
        }
    }

    protected virtual string CreateConcurrencyStamp()
    {
        return (GuidGenerator?.Create() ?? Guid.NewGuid()).ToString("N");
    }

    protected virtual void ApplyAbpConceptsForAddedEntity(DbEntityEntry entry)
    {
        CheckAndSetId(entry.Entity);
        SetMultiTenantId(entry.Entity);
        AuditPropertySetter?.SetCreationProperties(entry.Entity);
    }

    protected virtual void ApplyAbpConceptsForModifiedEntity(DbEntityEntry entry)
    {
        AuditPropertySetter?.SetModificationProperties(entry.Entity);
        if (entry.Entity is ISoftDelete softDelete && softDelete.IsDeleted)
        {
            AuditPropertySetter?.SetDeletionProperties(entry.Entity);
        }
    }

    protected virtual void ApplyAbpConceptsForDeletedEntity(DbEntityEntry entry)
    {
        if (entry.Entity is ISoftDelete)
        {
            entry.Reload();
            entry.State = EntityState.Modified;
            entry.CurrentValues[nameof(ISoftDelete.IsDeleted)] = true;
            AuditPropertySetter?.SetDeletionProperties(entry.Entity);
        }
    }

    protected virtual void CheckAndSetId(object entity)
    {
        if (entity is IEntity<Guid> entityWithGuidId && entityWithGuidId.Id == Guid.Empty)
        {
            var id = GuidGenerator?.Create() ?? Guid.NewGuid();
            EntityHelper.TrySetId(entityWithGuidId, () => id, checkForDisableIdGenerationAttribute: true);
        }
    }

    protected virtual void SetMultiTenantId(object entity)
    {
        if (entity is IMultiTenant multiTenantEntity && multiTenantEntity.TenantId == null && CurrentTenant?.Id != null)
        {
            var prop = entity.GetType().GetProperty(nameof(IMultiTenant.TenantId));
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(entity, CurrentTenant.Id);
            }
        }
    }

    private void SyncExtraPropertiesForBulkEntity(object entity)
    {
        if (!(entity is IHasExtraProperties))
        {
            return;
        }

        var property = GetExtraPropertiesJsonProperty(entity.GetType());
        if (property == null)
        {
            return;
        }

        var extraEntity = (IHasExtraProperties)entity;
        var json = ExtraPropertiesJsonHelper.Serialize(extraEntity);
        SetNormalizedExtraPropertiesJson(entity, property, extraEntity, json);
    }

    bool IAbpBulkDbContext.HasPendingBulkOperations => _bulkOperationQueue.HasItems;

    void IAbpBulkDbContext.EnqueueBulkOperation(BulkPendingOperation operation)
    {
        _bulkOperationQueue.Enqueue(operation);
    }

    Task<int> IAbpBulkDbContext.FlushPendingBulkOperationsAsync(
        BulkOperationContext? operationContext,
        CancellationToken cancellationToken)
    {
        return _bulkOperationQueue.FlushAsync(this, operationContext, cancellationToken);
    }

    int IAbpBulkDbContext.FlushPendingBulkOperations(BulkOperationContext? operationContext)
    {
        return _bulkOperationQueue.Flush(this, operationContext);
    }

    void IAbpBulkDbContext.PrepareEntityForBulkInsert(object entity)
    {
        CheckAndSetId(entity);
        SetMultiTenantId(entity);
        AuditPropertySetter?.SetCreationProperties(entity);
        if (entity is IHasConcurrencyStamp concurrencyEntity &&
            string.IsNullOrWhiteSpace(concurrencyEntity.ConcurrencyStamp))
        {
            concurrencyEntity.ConcurrencyStamp = CreateConcurrencyStamp();
        }

        SyncExtraPropertiesForBulkEntity(entity);
    }

    void IAbpBulkDbContext.PrepareEntityForBulkUpdate(object entity)
    {
        AuditPropertySetter?.SetModificationProperties(entity);
        if (entity is ISoftDelete softDelete && softDelete.IsDeleted)
        {
            AuditPropertySetter?.SetDeletionProperties(entity);
        }

        if (entity is IHasConcurrencyStamp concurrencyEntity)
        {
            concurrencyEntity.ConcurrencyStamp = CreateConcurrencyStamp();
        }

        SyncExtraPropertiesForBulkEntity(entity);
    }

    void IAbpBulkDbContext.PrepareEntityForBulkMerge(object entity)
    {
        CheckAndSetId(entity);
        SetMultiTenantId(entity);
        AuditPropertySetter?.SetCreationProperties(entity);
        AuditPropertySetter?.SetModificationProperties(entity);
        if (entity is IHasConcurrencyStamp concurrencyEntity)
        {
            concurrencyEntity.ConcurrencyStamp = CreateConcurrencyStamp();
        }

        SyncExtraPropertiesForBulkEntity(entity);
    }

    void IAbpBulkDbContext.ApplyAbpConceptsForBulkSaveChanges()
    {
        ApplyAbpConcepts();
    }
}
