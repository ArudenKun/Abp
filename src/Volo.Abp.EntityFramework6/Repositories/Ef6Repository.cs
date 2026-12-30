using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework6.Uow;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.EntityFramework6.Repositories;

/// <summary>
/// Entity Framework 6 implementation of ABP's <see cref="IRepository{TEntity}"/>.
/// Applies <see cref="ISoftDelete"/> and <see cref="IMultiTenant"/> data filters dynamically.
/// </summary>
public class Ef6Repository<TDbContext, TEntity> : RepositoryBase<TEntity>
    where TDbContext : DbContext
    where TEntity : class, IEntity
{
    private readonly IDbContextProvider<TDbContext> _dbContextProvider;

    public Ef6Repository(IDbContextProvider<TDbContext> dbContextProvider)
        : base("EntityFramework6")
    {
        _dbContextProvider = Check.NotNull(dbContextProvider, nameof(dbContextProvider));
    }

    protected virtual Task<TDbContext> GetDbContextAsync(CancellationToken cancellationToken = default)
    {
        return _dbContextProvider.GetDbContextAsync(cancellationToken);
    }

    protected virtual async Task<DbSet<TEntity>> GetDbSetAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        return dbContext.Set<TEntity>();
    }

    public override async Task<IQueryable<TEntity>> GetQueryableAsync()
    {
        var dbSet = await GetDbSetAsync();
        return ApplyEf6DataFilters(dbSet);
    }

    [Obsolete("Use GetQueryableAsync instead.")]
    protected override IQueryable<TEntity> GetQueryable()
    {
        var dbContext = Volo.Abp.Threading.AsyncHelper.RunSync(() => GetDbContextAsync());
        return ApplyEf6DataFilters(dbContext.Set<TEntity>());
    }

    protected virtual IQueryable<TEntity> ApplyEf6DataFilters(IQueryable<TEntity> query)
    {
        IQueryable<TEntity> result = query;

        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)) &&
            DataFilter.IsEnabled<ISoftDelete>())
        {
            var param = Expression.Parameter(typeof(TEntity), "e");
            var prop = Expression.Property(param, nameof(ISoftDelete.IsDeleted));
            var lambda = Expression.Lambda<Func<TEntity, bool>>(Expression.Not(prop), param);
            result = result.Where(lambda);
        }

        if (typeof(IMultiTenant).IsAssignableFrom(typeof(TEntity)) &&
            DataFilter.IsEnabled<IMultiTenant>())
        {
            var param = Expression.Parameter(typeof(TEntity), "e");
            var prop = Expression.Property(param, nameof(IMultiTenant.TenantId));
            var value = Expression.Constant(CurrentTenant.Id, typeof(Guid?));
            var lambda = Expression.Lambda<Func<TEntity, bool>>(Expression.Equal(prop, value), param);
            result = result.Where(lambda);
        }

        return result;
    }

    public override async Task<TEntity?> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(predicate, GetCancellationToken(cancellationToken));
    }

    public override async Task<List<TEntity>> GetListAsync(
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<List<TEntity>> GetListAsync(
        Expression<Func<TEntity, bool>> predicate,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query.Where(predicate).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<long> GetCountAsync(CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<List<TEntity>> GetPagedListAsync(
        int skipCount,
        int maxResultCount,
        string sorting,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<TEntity> InsertAsync(
        TEntity entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(entity, nameof(entity));

        var dbContext = await GetDbContextAsync(cancellationToken);
        var savedEntity = dbContext.Set<TEntity>().Add(entity);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }

        return savedEntity;
    }

    public override async Task<TEntity> UpdateAsync(
        TEntity entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(entity, nameof(entity));

        var dbContext = await GetDbContextAsync(cancellationToken);
        dbContext.Set<TEntity>().Attach(entity);
        dbContext.Entry(entity).State = EntityState.Modified;

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }

        return entity;
    }

    public override async Task DeleteAsync(
        TEntity entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(entity, nameof(entity));

        var dbContext = await GetDbContextAsync(cancellationToken);
        dbContext.Set<TEntity>().Attach(entity);
        dbContext.Set<TEntity>().Remove(entity);

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }
    }

    public override async Task DeleteAsync(
        Expression<Func<TEntity, bool>> predicate,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var entities = await GetListAsync(predicate, cancellationToken: cancellationToken);
        var dbContext = await GetDbContextAsync(cancellationToken);
        var dbSet = dbContext.Set<TEntity>();
        foreach (var entity in entities)
        {
            dbSet.Remove(entity);
        }

        if (autoSave)
        {
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }
    }

    public override async Task DeleteDirectAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        await DeleteAsync(predicate, autoSave: true, cancellationToken: cancellationToken);
    }
}

public class Ef6Repository<TDbContext, TEntity, TKey> : Ef6Repository<TDbContext, TEntity>, IRepository<TEntity, TKey>
    where TDbContext : DbContext
    where TEntity : class, IEntity<TKey>
{
    public Ef6Repository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TEntity> GetAsync(
        TKey id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, includeDetails, cancellationToken);
        if (entity == null)
        {
            throw new EntityNotFoundException(typeof(TEntity), id);
        }

        return entity;
    }

    public virtual async Task<TEntity?> FindAsync(
        TKey id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var param = Expression.Parameter(typeof(TEntity), "e");
        var prop = Expression.Property(param, nameof(IEntity<TKey>.Id));
        var value = Expression.Constant(id, typeof(TKey));
        var lambda = Expression.Lambda<Func<TEntity, bool>>(Expression.Equal(prop, value), param);
        return await FindAsync(lambda, includeDetails, cancellationToken);
    }

    public virtual async Task DeleteAsync(
        TKey id,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, cancellationToken: cancellationToken);
        if (entity != null)
        {
            await DeleteAsync(entity, autoSave, cancellationToken);
        }
    }

    public virtual async Task DeleteManyAsync(
        IEnumerable<TKey> ids,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        foreach (var id in ids)
        {
            await DeleteAsync(id, autoSave: false, cancellationToken: cancellationToken);
        }

        if (autoSave)
        {
            var dbContext = await GetDbContextAsync(cancellationToken);
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }
    }
}
