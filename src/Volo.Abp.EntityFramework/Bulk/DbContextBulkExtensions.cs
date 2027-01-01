using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Threading;

namespace Volo.Abp.EntityFramework;

public static class DbContextBulkExtensions
{
    public static int BulkInsert<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkInsertAsync(entities));
    }

    public static int BulkInsert<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkInsertOptions<TEntity> options)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkInsertAsync(entities, options));
    }

    public static int BulkInsert<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkInsertOptions<TEntity>> configure)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkInsertAsync(entities, configure));
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkInsertAsync(
            entities,
            new AbpBulkInsertOptions<TEntity>(),
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkInsertOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));

        var selection = BulkColumnSelection.Create(
            options.IncludeColumns,
            options.IgnoreColumns
        );

        return AbpBulkOperations.BulkInsertAsync(
            context,
            typeof(TEntity),
            AsObjects(entities),
            options,
            selection,
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkInsertOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkInsertAsync(
            entities,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static int BulkUpdate<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkUpdateAsync(entities));
    }

    public static int BulkUpdate<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkUpdateOptions<TEntity> options)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkUpdateAsync(entities, options));
    }

    public static int BulkUpdate<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkUpdateOptions<TEntity>> configure)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkUpdateAsync(entities, configure));
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkUpdateAsync(
            entities,
            new AbpBulkUpdateOptions<TEntity>(),
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkUpdateOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));

        var selection = BulkColumnSelection.Create(
            options.IncludeColumns,
            options.IgnoreColumns,
            options.MatchColumns
        );

        return AbpBulkOperations.BulkUpdateAsync(
            context,
            typeof(TEntity),
            AsObjects(entities),
            options,
            selection,
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkUpdateOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkUpdateAsync(
            entities,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkMergeAsync(entities));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkMergeOptions<TEntity> options)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkMergeAsync(entities, options));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkMergeOptions<TEntity>> configure)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkMergeAsync(entities, configure));
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkMergeAsync(
            entities,
            new AbpBulkMergeOptions<TEntity>(),
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkMergeOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));

        var selection = BulkColumnSelection.Create<TEntity>(
            match: options.MatchColumns,
            ignoreOnInsert: options.IgnoreColumnsOnInsert,
            ignoreOnUpdate: options.IgnoreColumnsOnUpdate
        );

        return AbpBulkOperations.BulkMergeAsync(
            context,
            typeof(TEntity),
            AsObjects(entities),
            options,
            selection,
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkMergeOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkMergeAsync(
            entities,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static int BulkDelete<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkDeleteAsync(entities));
    }

    public static int BulkDelete<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkDeleteOptions<TEntity> options)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkDeleteAsync(entities, options));
    }

    public static int BulkDelete<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkDeleteOptions<TEntity>> configure)
        where TEntity : class
    {
        return AsyncHelper.RunSync(() => context.BulkDeleteAsync(entities, configure));
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkDeleteAsync(
            entities,
            new AbpBulkDeleteOptions<TEntity>(),
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        AbpBulkDeleteOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));

        var selection = BulkColumnSelection.Create<TEntity>(
            match: options.MatchColumns
        );

        return AbpBulkOperations.BulkDeleteAsync(
            context,
            typeof(TEntity),
            AsObjects(entities),
            options,
            selection,
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this DbContext context,
        IEnumerable<TEntity> entities,
        Action<AbpBulkDeleteOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return context.BulkDeleteAsync(
            entities,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static int BulkSaveChanges(this DbContext context)
    {
        return AsyncHelper.RunSync(() => context.BulkSaveChangesAsync());
    }

    public static int BulkSaveChanges(
        this DbContext context,
        AbpBulkSaveChangesOptions options)
    {
        return AsyncHelper.RunSync(() => context.BulkSaveChangesAsync(options));
    }

    public static int BulkSaveChanges(
        this DbContext context,
        Action<AbpBulkSaveChangesOptions> configure)
    {
        return AsyncHelper.RunSync(() => context.BulkSaveChangesAsync(configure));
    }

    public static Task<int> BulkSaveChangesAsync(
        this DbContext context,
        CancellationToken cancellationToken = default)
    {
        return context.BulkSaveChangesAsync(
            new AbpBulkSaveChangesOptions(),
            cancellationToken
        );
    }

    public static Task<int> BulkSaveChangesAsync(
        this DbContext context,
        AbpBulkSaveChangesOptions options,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(options, nameof(options));
        return AbpBulkOperations.BulkSaveChangesAsync(context, options, cancellationToken);
    }

    public static Task<int> BulkSaveChangesAsync(
        this DbContext context,
        Action<AbpBulkSaveChangesOptions> configure,
        CancellationToken cancellationToken = default)
    {
        return context.BulkSaveChangesAsync(
            BuildOptions(configure),
            cancellationToken
        );
    }

    private static IEnumerable<object> AsObjects<TEntity>(IEnumerable<TEntity> entities)
        where TEntity : class
    {
        foreach (var entity in entities)
        {
            if (entity == null)
            {
                throw new AbpException("Bulk operations cannot process a null entity.");
            }

            yield return entity;
        }
    }

    private static TOptions BuildOptions<TOptions>(Action<TOptions> configure)
        where TOptions : new()
    {
        Check.NotNull(configure, nameof(configure));
        var options = new TOptions();
        configure(options);
        return options;
    }
}
