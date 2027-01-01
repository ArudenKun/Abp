using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.DynamicProxy;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.Threading;

namespace Volo.Abp.EntityFramework;

public static class RepositoryBulkExtensions
{
    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkInsertOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkInsertOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkInsertOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkInsert<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkInsertOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkInsertOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkInsertOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkInsertOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkInsertAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkInsertOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkInsertInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkUpdateOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkUpdateOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkUpdateOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkUpdate<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkUpdateOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkUpdateOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkUpdateOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkUpdateOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkUpdateAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkUpdateOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkUpdateInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            CancellationToken.None
        ));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            CancellationToken.None
        ));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkMergeOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            CancellationToken.None
        ));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkMergeOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkMergeOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            CancellationToken.None
        ));
    }

    public static AbpBulkMergeResult BulkMerge<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkMergeOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkMergeOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkMergeOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkMergeOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            cancellationToken
        );
    }

    public static Task<AbpBulkMergeResult> BulkMergeAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkMergeOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkMergeInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            CancellationToken.None
        ));
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkDeleteOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkDeleteOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkDeleteOptions<TEntity> options)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            CancellationToken.None
        ));
    }

    public static int BulkDelete<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkDeleteOptions<TEntity>> configure)
        where TEntity : class, IEntity
    {
        return AsyncHelper.RunSync(() => BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            CancellationToken.None
        ));
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            options: null,
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        AbpBulkDeleteOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        Action<AbpBulkDeleteOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave: false,
            BuildOptions(configure),
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkDeleteOptions<TEntity> options,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            options,
            cancellationToken
        );
    }

    public static Task<int> BulkDeleteAsync<TEntity>(
        this IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        Action<AbpBulkDeleteOptions<TEntity>> configure,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        return BulkDeleteInternalAsync(
            repository,
            entities,
            autoSave,
            BuildOptions(configure),
            cancellationToken
        );
    }

    private static async Task<int> BulkInsertInternalAsync<TEntity>(
        IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkInsertOptions<TEntity>? options,
        CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        Check.NotNull(repository, nameof(repository));
        Check.NotNull(entities, nameof(entities));

        var effectiveOptions = options ?? new AbpBulkInsertOptions<TEntity>();
        var selection = BulkColumnSelection.Create(
            effectiveOptions.IncludeColumns,
            effectiveOptions.IgnoreColumns
        );
        var dbContext = await GetDbContextAsync(repository, cancellationToken).ConfigureAwait(false);

        if (!autoSave)
        {
            var list = Materialize(entities);
            if (list.Count == 0)
            {
                return 0;
            }

            Enqueue(dbContext, typeof(TEntity), BulkOperationKind.Insert, list, effectiveOptions, selection);
            return list.Count;
        }

        return await AbpBulkOperations.BulkInsertAsync(
            dbContext,
            typeof(TEntity),
            AsObjects(entities),
            effectiveOptions,
            selection,
            cancellationToken
        ).ConfigureAwait(false);
    }

    private static async Task<int> BulkUpdateInternalAsync<TEntity>(
        IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkUpdateOptions<TEntity>? options,
        CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        Check.NotNull(repository, nameof(repository));
        Check.NotNull(entities, nameof(entities));

        var effectiveOptions = options ?? new AbpBulkUpdateOptions<TEntity>();
        var selection = BulkColumnSelection.Create(
            effectiveOptions.IncludeColumns,
            effectiveOptions.IgnoreColumns,
            effectiveOptions.MatchColumns
        );
        var dbContext = await GetDbContextAsync(repository, cancellationToken).ConfigureAwait(false);

        if (!autoSave)
        {
            var list = Materialize(entities);
            if (list.Count == 0)
            {
                return 0;
            }

            Enqueue(dbContext, typeof(TEntity), BulkOperationKind.Update, list, effectiveOptions, selection);
            return list.Count;
        }

        return await AbpBulkOperations.BulkUpdateAsync(
            dbContext,
            typeof(TEntity),
            AsObjects(entities),
            effectiveOptions,
            selection,
            cancellationToken
        ).ConfigureAwait(false);
    }

    private static async Task<AbpBulkMergeResult> BulkMergeInternalAsync<TEntity>(
        IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkMergeOptions<TEntity>? options,
        CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        Check.NotNull(repository, nameof(repository));
        Check.NotNull(entities, nameof(entities));

        var effectiveOptions = options ?? new AbpBulkMergeOptions<TEntity>();
        var selection = BulkColumnSelection.Create<TEntity>(
            match: effectiveOptions.MatchColumns,
            ignoreOnInsert: effectiveOptions.IgnoreColumnsOnInsert,
            ignoreOnUpdate: effectiveOptions.IgnoreColumnsOnUpdate
        );
        var dbContext = await GetDbContextAsync(repository, cancellationToken).ConfigureAwait(false);

        if (!autoSave)
        {
            var list = Materialize(entities);
            if (list.Count == 0)
            {
                return new AbpBulkMergeResult();
            }

            Enqueue(dbContext, typeof(TEntity), BulkOperationKind.Merge, list, effectiveOptions, selection);
            return new AbpBulkMergeResult { RowsAffected = list.Count };
        }

        return await AbpBulkOperations.BulkMergeAsync(
            dbContext,
            typeof(TEntity),
            AsObjects(entities),
            effectiveOptions,
            selection,
            cancellationToken
        ).ConfigureAwait(false);
    }

    private static async Task<int> BulkDeleteInternalAsync<TEntity>(
        IBasicRepository<TEntity> repository,
        IEnumerable<TEntity> entities,
        bool autoSave,
        AbpBulkDeleteOptions<TEntity>? options,
        CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        Check.NotNull(repository, nameof(repository));
        Check.NotNull(entities, nameof(entities));

        var effectiveOptions = options ?? new AbpBulkDeleteOptions<TEntity>();
        var selection = BulkColumnSelection.Create<TEntity>(
            match: effectiveOptions.MatchColumns
        );
        var dbContext = await GetDbContextAsync(repository, cancellationToken).ConfigureAwait(false);

        if (!autoSave)
        {
            var list = Materialize(entities);
            if (list.Count == 0)
            {
                return 0;
            }

            Enqueue(dbContext, typeof(TEntity), BulkOperationKind.Delete, list, effectiveOptions, selection);
            return list.Count;
        }

        return await AbpBulkOperations.BulkDeleteAsync(
            dbContext,
            typeof(TEntity),
            AsObjects(entities),
            effectiveOptions,
            selection,
            cancellationToken
        ).ConfigureAwait(false);
    }

    private static async Task<DbContext> GetDbContextAsync<TEntity>(
        IBasicRepository<TEntity> repository,
        CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        var unwrapped = ProxyHelper.UnProxy(repository);
        if (unwrapped is IEfBulkOperationRepositoryAccessor accessor)
        {
            return await accessor
                .GetDbContextForBulkOperationAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        throw new AbpException(
            $"Repository-level bulk operations require a repository backed by '{typeof(EfRepository<,>).FullName}'. " +
            $"Use the DbContext bulk extensions instead for repository '{repository.GetType().FullName}'."
        );
    }

    private static void Enqueue(
        DbContext context,
        Type entityType,
        BulkOperationKind kind,
        IReadOnlyList<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection)
    {
        if (!(context is IAbpBulkDbContext abpBulkDbContext))
        {
            throw new NotSupportedException(
                "Deferred bulk operations (autoSave: false) require an AbpDbContext. Use autoSave: true or the DbContext bulk extensions."
            );
        }

        abpBulkDbContext.EnqueueBulkOperation(
            new BulkPendingOperation(kind, entityType, entities, options, selection)
        );
    }

    private static List<object> Materialize<TEntity>(IEnumerable<TEntity> entities)
        where TEntity : class
    {
        var list = new List<object>();
        foreach (var entity in entities)
        {
            if (entity == null)
            {
                throw new AbpException("Bulk operations cannot process a null entity.");
            }

            list.Add(entity);
        }

        return list;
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
