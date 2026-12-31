using System;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Core.Objects;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EntityFramework.DynamicFilters;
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
public abstract class AbpDbContext<TDbContext> : DbContext, ITransientDependency, IAbpDataFilterContext
    where TDbContext : DbContext
{
    public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

    protected ICurrentTenant? CurrentTenant => LazyServiceProvider?.LazyGetService<ICurrentTenant>();

    protected Guid? CurrentTenantId => CurrentTenant?.Id;

    protected IAuditPropertySetter? AuditPropertySetter => LazyServiceProvider?.LazyGetService<IAuditPropertySetter>();

    protected IGuidGenerator? GuidGenerator => LazyServiceProvider?.LazyGetService<IGuidGenerator>();

    protected IClock? Clock => LazyServiceProvider?.LazyGetService<IClock>();

    protected IDataFilter? DataFilter => LazyServiceProvider?.LazyGetService<IDataFilter>();

    protected IEntityChangeEventHelper? EntityChangeEventHelper =>
        LazyServiceProvider?.LazyGetService<IEntityChangeEventHelper>();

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
            (AbpDbContext<TDbContext> context) => context.CurrentTenantId
        );
        AbpDataFilterModelBuilderExtensions.EnableDataFilter<IMultiTenant>(
            modelBuilder,
            AbpDataFilterNames.MultiTenant
        );
    }

    public override int SaveChanges()
    {
        ApplyAbpConcepts();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        ApplyAbpConcepts();
        return base.SaveChangesAsync(cancellationToken);
    }

    protected virtual void ApplyAbpConcepts()
    {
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

            PublishAbpEntityChangeEvent(entry, originalState);
        }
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
}
