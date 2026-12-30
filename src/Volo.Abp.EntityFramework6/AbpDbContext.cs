using System;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Core.Objects;
using System.Data.Entity.Infrastructure;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace Volo.Abp.EntityFramework6;

/// <summary>
/// Base <see cref="DbContext"/> for Entity Framework 6 with automatic ABP audit property setting,
/// soft-delete handling, and GUID primary key generation.
/// </summary>
public abstract class AbpDbContext<TDbContext> : DbContext, ITransientDependency
    where TDbContext : DbContext
{
    public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

    protected ICurrentTenant? CurrentTenant => LazyServiceProvider?.LazyGetService<ICurrentTenant>();

    protected IAuditPropertySetter? AuditPropertySetter => LazyServiceProvider?.LazyGetService<IAuditPropertySetter>();

    protected IGuidGenerator? GuidGenerator => LazyServiceProvider?.LazyGetService<IGuidGenerator>();

    protected IClock? Clock => LazyServiceProvider?.LazyGetService<IClock>();

    protected IDataFilter? DataFilter => LazyServiceProvider?.LazyGetService<IDataFilter>();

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
        foreach (var entry in ChangeTracker.Entries())
        {
            switch (entry.State)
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
