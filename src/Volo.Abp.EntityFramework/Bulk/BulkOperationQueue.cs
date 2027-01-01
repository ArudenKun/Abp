using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Threading;

namespace Volo.Abp.EntityFramework;

internal enum BulkOperationKind
{
    Insert,
    Update,
    Merge,
    Delete
}

internal sealed class BulkPendingOperation
{
    public BulkOperationKind Kind { get; }

    public Type EntityType { get; }

    public IReadOnlyList<object> Entities { get; }

    public AbpBulkOptions Options { get; }

    public BulkColumnSelection Selection { get; }

    public BulkPendingOperation(
        BulkOperationKind kind,
        Type entityType,
        IReadOnlyList<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection)
    {
        Kind = kind;
        EntityType = entityType;
        Entities = entities;
        Options = options;
        Selection = selection;
    }

    public Task<int> ExecuteAsync(
        DbContext context,
        BulkOperationContext operationContext,
        CancellationToken cancellationToken)
    {
        switch (Kind)
        {
            case BulkOperationKind.Insert:
                return AbpBulkOperations.InsertEntitiesAsync(
                    context,
                    EntityType,
                    Entities,
                    Options,
                    Selection,
                    operationContext,
                    applyAbpConcepts: true,
                    cancellationToken
                );
            case BulkOperationKind.Update:
                return AbpBulkOperations.UpdateEntitiesAsync(
                    context,
                    EntityType,
                    Entities,
                    Options,
                    Selection,
                    operationContext,
                    applyAbpConcepts: true,
                    cancellationToken
                );
            case BulkOperationKind.Delete:
                return AbpBulkOperations.DeleteEntitiesAsync(
                    context,
                    EntityType,
                    Entities,
                    Options,
                    Selection,
                    operationContext,
                    cancellationToken
                );
            case BulkOperationKind.Merge:
                return MergeAsync(context, operationContext, cancellationToken);
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private async Task<int> MergeAsync(
        DbContext context,
        BulkOperationContext operationContext,
        CancellationToken cancellationToken)
    {
        var result = await AbpBulkOperations.MergeEntitiesAsync(
            context,
            EntityType,
            Entities,
            Options,
            Selection,
            operationContext,
            applyAbpConcepts: true,
            cancellationToken
        ).ConfigureAwait(false);
        return result.RowsAffected;
    }
}

internal sealed class BulkOperationQueue
{
    private readonly List<BulkPendingOperation> _pending = new();

    public bool HasItems
    {
        get
        {
            lock (_pending)
            {
                return _pending.Count > 0;
            }
        }
    }

    public void Enqueue(BulkPendingOperation operation)
    {
        Check.NotNull(operation, nameof(operation));
        lock (_pending)
        {
            _pending.Add(operation);
        }
    }

    public async Task<int> FlushAsync(
        DbContext context,
        BulkOperationContext? operationContext,
        CancellationToken cancellationToken)
    {
        List<BulkPendingOperation> batch;
        lock (_pending)
        {
            if (_pending.Count == 0)
            {
                return 0;
            }

            batch = new List<BulkPendingOperation>(_pending);
        }

        var total = 0;
        if (operationContext != null)
        {
            foreach (var operation in batch)
            {
                total += await operation
                    .ExecuteAsync(context, operationContext, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        else
        {
            var useTransaction = false;
            int? commandTimeout = null;
            foreach (var operation in batch)
            {
                useTransaction |= operation.Options.UseTransaction;
                commandTimeout ??= operation.Options.CommandTimeout;
            }

            using var ownContext = await BulkOperationContext.CreateAsync(
                context,
                useTransaction,
                commandTimeout,
                cancellationToken
            ).ConfigureAwait(false);

            try
            {
                foreach (var operation in batch)
                {
                    total += await operation
                        .ExecuteAsync(context, ownContext, cancellationToken)
                        .ConfigureAwait(false);
                }

                ownContext.Commit();
            }
            catch
            {
                ownContext.Rollback();
                throw;
            }
        }

        lock (_pending)
        {
            foreach (var operation in batch)
            {
                _pending.Remove(operation);
            }
        }

        return total;
    }

    public int Flush(DbContext context, BulkOperationContext? operationContext)
    {
        return AsyncHelper.RunSync(
            () => FlushAsync(context, operationContext, CancellationToken.None)
        );
    }
}

internal interface IAbpBulkDbContext
{
    bool HasPendingBulkOperations { get; }

    void EnqueueBulkOperation(BulkPendingOperation operation);

    Task<int> FlushPendingBulkOperationsAsync(
        BulkOperationContext? operationContext,
        CancellationToken cancellationToken);

    int FlushPendingBulkOperations(BulkOperationContext? operationContext);

    void PrepareEntityForBulkInsert(object entity);

    void PrepareEntityForBulkUpdate(object entity);

    void PrepareEntityForBulkMerge(object entity);

    void ApplyAbpConceptsForBulkSaveChanges();
}

internal interface IEfBulkOperationRepositoryAccessor
{
    Task<DbContext> GetDbContextForBulkOperationAsync(CancellationToken cancellationToken);
}
