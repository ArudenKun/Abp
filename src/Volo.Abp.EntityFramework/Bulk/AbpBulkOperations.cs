using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.EntityFramework;

internal static class AbpBulkOperations
{
    public static async Task<int> BulkInsertAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));
        Check.NotNull(selection, nameof(selection));
        ValidateOptions(options);

        using var operationContext = await BulkOperationContext
            .CreateAsync(context, options.UseTransaction, options.CommandTimeout, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var result = await InsertEntitiesAsync(
                context,
                entityType,
                entities,
                options,
                selection,
                operationContext,
                applyAbpConcepts: true,
                cancellationToken
            ).ConfigureAwait(false);
            operationContext.Commit();
            return result;
        }
        catch
        {
            operationContext.Rollback();
            throw;
        }
    }

    public static async Task<int> BulkUpdateAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));
        Check.NotNull(selection, nameof(selection));
        ValidateOptions(options);

        using var operationContext = await BulkOperationContext
            .CreateAsync(context, options.UseTransaction, options.CommandTimeout, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var result = await UpdateEntitiesAsync(
                context,
                entityType,
                entities,
                options,
                selection,
                operationContext,
                applyAbpConcepts: true,
                cancellationToken
            ).ConfigureAwait(false);
            operationContext.Commit();
            return result;
        }
        catch
        {
            operationContext.Rollback();
            throw;
        }
    }

    public static async Task<AbpBulkMergeResult> BulkMergeAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));
        Check.NotNull(selection, nameof(selection));
        ValidateOptions(options);

        using var operationContext = await BulkOperationContext
            .CreateAsync(context, options.UseTransaction, options.CommandTimeout, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var result = await MergeEntitiesAsync(
                context,
                entityType,
                entities,
                options,
                selection,
                operationContext,
                applyAbpConcepts: true,
                cancellationToken
            ).ConfigureAwait(false);
            operationContext.Commit();
            return result;
        }
        catch
        {
            operationContext.Rollback();
            throw;
        }
    }

    public static async Task<int> BulkDeleteAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entities, nameof(entities));
        Check.NotNull(options, nameof(options));
        Check.NotNull(selection, nameof(selection));
        ValidateOptions(options);

        using var operationContext = await BulkOperationContext
            .CreateAsync(context, options.UseTransaction, options.CommandTimeout, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var result = await DeleteEntitiesAsync(
                context,
                entityType,
                entities,
                options,
                selection,
                operationContext,
                cancellationToken
            ).ConfigureAwait(false);
            operationContext.Commit();
            return result;
        }
        catch
        {
            operationContext.Rollback();
            throw;
        }
    }

    public static async Task<int> BulkSaveChangesAsync(
        DbContext context,
        AbpBulkSaveChangesOptions options,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(options, nameof(options));
        ValidateOptions(options);

        context.ChangeTracker.DetectChanges();
        var entries = context.ChangeTracker
            .Entries()
            .Where(e =>
                e.State == EntityState.Added ||
                e.State == EntityState.Modified ||
                e.State == EntityState.Deleted
            )
            .ToList();

        // EF6's normal SaveChanges path owns optimistic concurrency checks and
        // concurrency-stamp rotation for entities implementing IHasConcurrencyStamp.
        if (entries.Any(e => e.Entity is IHasConcurrencyStamp))
        {
            return await context
                .SaveChangesAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        if (context is IAbpBulkDbContext abpBulkDbContext)
        {
            abpBulkDbContext.ApplyAbpConceptsForBulkSaveChanges();
        }
        else
        {
            context.ChangeTracker.DetectChanges();
        }

        context.ChangeTracker.DetectChanges();

        entries = context.ChangeTracker
            .Entries()
            .Where(e =>
                e.State == EntityState.Added ||
                e.State == EntityState.Modified ||
                e.State == EntityState.Deleted
            )
            .ToList();

        var hasPendingBulkOperations =
            context is IAbpBulkDbContext bulkDbContext && bulkDbContext.HasPendingBulkOperations;
        if (entries.Count == 0 && !hasPendingBulkOperations)
        {
            return 0;
        }

        using var operationContext = await BulkOperationContext
            .CreateAsync(context, options.UseTransaction, options.CommandTimeout, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var total = 0;
            total += await ProcessEntryStateAsync(
                context,
                entries,
                EntityState.Added,
                options,
                operationContext,
                cancellationToken
            ).ConfigureAwait(false);
            total += await ProcessEntryStateAsync(
                context,
                entries,
                EntityState.Modified,
                options,
                operationContext,
                cancellationToken
            ).ConfigureAwait(false);
            total += await ProcessEntryStateAsync(
                context,
                entries,
                EntityState.Deleted,
                options,
                operationContext,
                cancellationToken
            ).ConfigureAwait(false);

            if (context is IAbpBulkDbContext bulkDbContextWithPending &&
                bulkDbContextWithPending.HasPendingBulkOperations)
            {
                total += await bulkDbContextWithPending
                    .FlushPendingBulkOperationsAsync(operationContext, cancellationToken)
                    .ConfigureAwait(false);
            }

            operationContext.Commit();

            if (options.AcceptAllChangesOnSuccess)
            {
                foreach (var entry in entries)
                {
                    if (entry.State == EntityState.Deleted)
                    {
                        entry.State = EntityState.Detached;
                    }
                    else if (entry.State == EntityState.Added)
                    {
                        entry.CurrentValues.SetValues(entry.Entity);
                        entry.State = EntityState.Unchanged;
                        entry.OriginalValues.SetValues(entry.CurrentValues);
                    }
                    else if (entry.State == EntityState.Modified)
                    {
                        entry.CurrentValues.SetValues(entry.Entity);
                        entry.OriginalValues.SetValues(entry.CurrentValues);
                        entry.State = EntityState.Unchanged;
                    }
                }
            }

            return total;
        }
        catch
        {
            operationContext.Rollback();
            throw;
        }
    }

    internal static async Task<int> InsertEntitiesAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        BulkOperationContext operationContext,
        bool applyAbpConcepts,
        CancellationToken cancellationToken)
    {
        ValidateOptions(options);
        var mapping = BulkTableMapping.Get(context, entityType);
        var insertColumns = GetInsertColumns(mapping, options, selection);
        if (insertColumns.Count == 0)
        {
            throw new AbpException(
                $"No columns were selected for bulk insert of entity '{mapping.EntityType.FullName}'."
            );
        }

        var generatedColumns = mapping.Columns
            .Where(c =>
                c.IsStoreGeneratedComputed ||
                (!options.KeepIdentity && c.IsStoreGeneratedIdentity)
            )
            .ToList();

        var prepareEntity = GetPrepareEntityAction(
            context,
            BulkOperationKind.Insert,
            applyAbpConcepts
        );

        if (!options.MapGeneratedValues || generatedColumns.Count == 0)
        {
            return await DirectInsertAsync(
                context,
                operationContext,
                mapping,
                insertColumns,
                entities,
                options,
                prepareEntity,
                cancellationToken
            ).ConfigureAwait(false);
        }

        return await ProcessChunksAsync(
            entities,
            options.BatchSize,
            chunk => InsertWithGeneratedValuesChunkAsync(
                context,
                operationContext,
                mapping,
                insertColumns,
                generatedColumns,
                chunk,
                options,
                prepareEntity,
                cancellationToken
            )
        ).ConfigureAwait(false);
    }

    internal static async Task<int> UpdateEntitiesAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        BulkOperationContext operationContext,
        bool applyAbpConcepts,
        CancellationToken cancellationToken)
    {
        ValidateOptions(options);
        var mapping = BulkTableMapping.Get(context, entityType);
        var matchColumns = GetMatchColumns(mapping, selection.Match);
        ValidateSelectionNames(mapping, selection.Include, nameof(BulkColumnSelection.Include));
        ValidateSelectionNames(mapping, selection.Ignore, nameof(BulkColumnSelection.Ignore));
        ValidateMatchColumnsNotIgnored(mapping, selection.Ignore, matchColumns);

        var matchPropertyNames = new HashSet<string>(
            matchColumns.Select(c => c.PropertyName),
            StringComparer.Ordinal
        );

        var updateColumns = mapping.Columns
            .Where(c =>
                !c.IsStoreGeneratedComputed &&
                !c.IsStoreGeneratedIdentity &&
                !matchPropertyNames.Contains(c.PropertyName)
            )
            .Where(c =>
                selection.Include == null || selection.Include.Contains(c.PropertyName)
            )
            .Where(c =>
                selection.Ignore == null || !selection.Ignore.Contains(c.PropertyName)
            )
            .ToList();

        if (updateColumns.Count == 0)
        {
            throw new AbpException(
                $"No columns were selected for bulk update of entity '{mapping.EntityType.FullName}'."
            );
        }

        var prepareEntity = GetPrepareEntityAction(
            context,
            BulkOperationKind.Update,
            applyAbpConcepts
        );

        var stagingColumns = SelectMappingColumns(mapping, matchColumns.Concat(updateColumns));

        return await ProcessChunksAsync(
            entities,
            options.BatchSize,
            chunk => UpdateChunkAsync(
                operationContext,
                mapping,
                stagingColumns,
                matchColumns,
                updateColumns,
                chunk,
                options,
                prepareEntity,
                cancellationToken
            )
        ).ConfigureAwait(false);
    }

    internal static async Task<int> DeleteEntitiesAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        BulkOperationContext operationContext,
        CancellationToken cancellationToken)
    {
        ValidateOptions(options);
        var mapping = BulkTableMapping.Get(context, entityType);
        var matchColumns = GetMatchColumns(mapping, selection.Match);

        return await ProcessChunksAsync(
            entities,
            options.BatchSize,
            chunk => DeleteChunkAsync(
                operationContext,
                mapping,
                matchColumns,
                chunk,
                options,
                cancellationToken
            )
        ).ConfigureAwait(false);
    }

    internal static async Task<AbpBulkMergeResult> MergeEntitiesAsync(
        DbContext context,
        Type entityType,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        BulkColumnSelection selection,
        BulkOperationContext operationContext,
        bool applyAbpConcepts,
        CancellationToken cancellationToken)
    {
        ValidateOptions(options);
        var mapping = BulkTableMapping.Get(context, entityType);
        var matchColumns = GetMatchColumns(mapping, selection.Match);

        ValidateSelectionNames(
            mapping,
            selection.IgnoreOnInsert,
            nameof(BulkColumnSelection.IgnoreOnInsert)
        );
        ValidateSelectionNames(
            mapping,
            selection.IgnoreOnUpdate,
            nameof(BulkColumnSelection.IgnoreOnUpdate)
        );

        var matchPropertyNames = new HashSet<string>(
            matchColumns.Select(c => c.PropertyName),
            StringComparer.Ordinal
        );

        var insertColumns = mapping.Columns
            .Where(c =>
                !c.IsStoreGeneratedComputed &&
                (options.KeepIdentity || !c.IsStoreGeneratedIdentity)
            )
            .Where(c =>
                selection.IgnoreOnInsert == null ||
                !selection.IgnoreOnInsert.Contains(c.PropertyName)
            )
            .ToList();

        var updateColumns = mapping.Columns
            .Where(c =>
                !c.IsStoreGeneratedComputed &&
                !c.IsStoreGeneratedIdentity &&
                !matchPropertyNames.Contains(c.PropertyName)
            )
            .Where(c =>
                selection.IgnoreOnUpdate == null ||
                !selection.IgnoreOnUpdate.Contains(c.PropertyName)
            )
            .ToList();

        if (insertColumns.Count == 0 && updateColumns.Count == 0)
        {
            throw new AbpException(
                $"No columns were selected for bulk merge of entity '{mapping.EntityType.FullName}'."
            );
        }

        var generatedColumns = mapping.Columns
            .Where(c =>
                c.IsStoreGeneratedComputed ||
                (!options.KeepIdentity && c.IsStoreGeneratedIdentity)
            )
            .ToList();

        var prepareEntity = GetPrepareEntityAction(
            context,
            BulkOperationKind.Merge,
            applyAbpConcepts
        );

        var result = new AbpBulkMergeResult();
        await ProcessChunksAsync(
            entities,
            options.BatchSize,
            async chunk =>
            {
                var chunkResult = await MergeChunkAsync(
                    operationContext,
                    mapping,
                    matchColumns,
                    insertColumns,
                    updateColumns,
                    generatedColumns,
                    chunk,
                    options,
                    prepareEntity,
                    cancellationToken
                ).ConfigureAwait(false);

                result.RowsAffected += chunkResult.RowsAffected;
                result.RowsInserted += chunkResult.RowsInserted;
                result.RowsUpdated += chunkResult.RowsUpdated;
                return chunkResult.RowsAffected;
            }
        ).ConfigureAwait(false);

        return result;
    }

    private static async Task<int> ProcessEntryStateAsync(
        DbContext context,
        IReadOnlyList<System.Data.Entity.Infrastructure.DbEntityEntry> entries,
        EntityState state,
        AbpBulkSaveChangesOptions options,
        BulkOperationContext operationContext,
        CancellationToken cancellationToken)
    {
        var total = 0;
        var groups = entries
            .Where(e => e.State == state)
            .GroupBy(e => e.Entity.GetType());

        foreach (var group in groups)
        {
            var entities = group.Select(e => e.Entity).Cast<object>().ToList();
            switch (state)
            {
                case EntityState.Added:
                    total += await InsertEntitiesAsync(
                        context,
                        group.Key,
                        entities,
                        options,
                        new BulkColumnSelection(),
                        operationContext,
                        applyAbpConcepts: false,
                        cancellationToken
                    ).ConfigureAwait(false);
                    break;
                case EntityState.Modified:
                    total += await UpdateEntitiesAsync(
                        context,
                        group.Key,
                        entities,
                        options,
                        new BulkColumnSelection(),
                        operationContext,
                        applyAbpConcepts: false,
                        cancellationToken
                    ).ConfigureAwait(false);
                    break;
                case EntityState.Deleted:
                    total += await DeleteEntitiesAsync(
                        context,
                        group.Key,
                        entities,
                        options,
                        new BulkColumnSelection(),
                        operationContext,
                        cancellationToken
                    ).ConfigureAwait(false);
                    break;
            }
        }

        return total;
    }

    private static async Task<int> DirectInsertAsync(
        DbContext context,
        BulkOperationContext operationContext,
        BulkTableMapping mapping,
        IReadOnlyList<BulkColumnMapping> insertColumns,
        IEnumerable<object> entities,
        AbpBulkOptions options,
        Action<object>? prepareEntity,
        CancellationToken cancellationToken)
    {
        var fieldSet = BuildFieldSet(insertColumns, mapping.Conditions);
        using var reader = new BulkEntityDataReader(
            fieldSet.Fields,
            entities,
            prepareEntity
        );

        if (!reader.HasAnyRows())
        {
            return 0;
        }

        await WriteToServerAsync(
            context,
            operationContext,
            mapping.QualifiedTableName,
            fieldSet.ColumnNames,
            reader,
            options,
            options.KeepIdentity,
            cancellationToken
        ).ConfigureAwait(false);

        return checked((int)reader.RowsRead);
    }

    private static async Task<int> InsertWithGeneratedValuesChunkAsync(
        DbContext context,
        BulkOperationContext operationContext,
        BulkTableMapping mapping,
        IReadOnlyList<BulkColumnMapping> insertColumns,
        IReadOnlyList<BulkColumnMapping> generatedColumns,
        List<object> chunk,
        AbpBulkOptions options,
        Action<object>? prepareEntity,
        CancellationToken cancellationToken)
    {
        var tempTableName = CreateTempTableName();
        var fieldSet = BuildFieldSet(insertColumns, mapping.Conditions);
        var stagingColumnNames = fieldSet.ColumnNames;

        try
        {
            await CreateTempTableAsync(
                operationContext,
                mapping.QualifiedTableName,
                tempTableName,
                stagingColumnNames,
                includeRowId: true,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);

            using (var reader = new BulkEntityDataReader(
                fieldSet.Fields,
                chunk,
                prepareEntity,
                includeRowId: true
            ))
            {
                var destinationColumns = new List<string>(stagingColumnNames)
                {
                    BulkEntityDataReader.InternalRowIdColumnName
                };
                await WriteToServerAsync(
                    context,
                    operationContext,
                    $"[{tempTableName}]",
                    destinationColumns,
                    reader,
                    options,
                    forceKeepIdentity: true,
                    cancellationToken
                ).ConfigureAwait(false);
            }

            var insertColumnSql = string.Join(
                ", ",
                stagingColumnNames.Select(QuoteIdentifier)
            );
            var valuesSql = string.Join(
                ", ",
                stagingColumnNames.Select(c => $"s.{QuoteIdentifier(c)}")
            );
            var outputSql = new List<string>
            {
                "$action",
                $"s.{QuoteIdentifier(BulkEntityDataReader.InternalRowIdColumnName)}"
            };
            outputSql.AddRange(
                generatedColumns.Select(c => $"inserted.{QuoteIdentifier(c.ColumnName)}")
            );

            var mergeSql =
                $"MERGE {mapping.QualifiedTableName} AS t " +
                $"USING [{tempTableName}] AS s ON 1 = 0 " +
                $"WHEN NOT MATCHED THEN INSERT ({insertColumnSql}) VALUES ({valuesSql}) " +
                $"OUTPUT {string.Join(", ", outputSql)};";

            var identityInsertToggled = false;
            try
            {
                if (options.KeepIdentity && mapping.HasIdentity)
                {
                    await SetIdentityInsertAsync(
                        operationContext,
                        mapping.QualifiedTableName,
                        true,
                        options.CommandTimeout,
                        cancellationToken
                    ).ConfigureAwait(false);
                    identityInsertToggled = true;
                }

                var affected = 0;
                using (var command = CreateCommand(operationContext, mergeSql, options.CommandTimeout))
                using (var reader = await command
                    .ExecuteReaderAsync(cancellationToken)
                    .ConfigureAwait(false))
                {
                    while (reader.Read())
                    {
                        affected++;
                        var rowId = Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture);
                        var entity = chunk[checked((int)rowId - 1)];
                        for (var i = 0; i < generatedColumns.Count; i++)
                        {
                            SetEntityValue(
                                generatedColumns[i],
                                entity,
                                reader.GetValue(i + 2)
                            );
                        }
                    }
                }

                return affected;
            }
            finally
            {
                if (identityInsertToggled)
                {
                    await SetIdentityInsertAsync(
                        operationContext,
                        mapping.QualifiedTableName,
                        false,
                        options.CommandTimeout,
                        cancellationToken
                    ).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            await DropTempTableAsync(
                operationContext,
                tempTableName,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);
        }
    }

    private static async Task<int> UpdateChunkAsync(
        BulkOperationContext operationContext,
        BulkTableMapping mapping,
        IReadOnlyList<BulkColumnMapping> stagingColumns,
        IReadOnlyList<BulkColumnMapping> matchColumns,
        IReadOnlyList<BulkColumnMapping> updateColumns,
        List<object> chunk,
        AbpBulkOptions options,
        Action<object>? prepareEntity,
        CancellationToken cancellationToken)
    {
        var tempTableName = CreateTempTableName();
        var fieldSet = BuildFieldSet(stagingColumns, Array.Empty<BulkConditionMapping>());
        var stagingColumnNames = fieldSet.ColumnNames;

        try
        {
            await CreateTempTableAsync(
                operationContext,
                mapping.QualifiedTableName,
                tempTableName,
                stagingColumnNames,
                includeRowId: false,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);

            using (var reader = new BulkEntityDataReader(
                fieldSet.Fields,
                chunk,
                prepareEntity
            ))
            {
                await WriteToServerAsync(
                    operationContext.Context,
                    operationContext,
                    $"[{tempTableName}]",
                    stagingColumnNames,
                    reader,
                    options,
                    forceKeepIdentity: true,
                    cancellationToken
                ).ConfigureAwait(false);
            }

            var setSql = string.Join(
                ", ",
                updateColumns.Select(c =>
                    $"t.{QuoteIdentifier(c.ColumnName)} = s.{QuoteIdentifier(c.ColumnName)}"
                )
            );
            var joinSql = BuildMatchCondition("t", "s", matchColumns);
            var sql =
                $"UPDATE t SET {setSql} " +
                $"FROM {mapping.QualifiedTableName} AS t " +
                $"INNER JOIN [{tempTableName}] AS s ON {joinSql};";

            using var command = CreateCommand(operationContext, sql, options.CommandTimeout);
            return await command
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await DropTempTableAsync(
                operationContext,
                tempTableName,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);
        }
    }

    private static async Task<int> DeleteChunkAsync(
        BulkOperationContext operationContext,
        BulkTableMapping mapping,
        IReadOnlyList<BulkColumnMapping> matchColumns,
        List<object> chunk,
        AbpBulkOptions options,
        CancellationToken cancellationToken)
    {
        var tempTableName = CreateTempTableName();
        var fieldSet = BuildFieldSet(matchColumns, Array.Empty<BulkConditionMapping>());
        var stagingColumnNames = fieldSet.ColumnNames;

        try
        {
            await CreateTempTableAsync(
                operationContext,
                mapping.QualifiedTableName,
                tempTableName,
                stagingColumnNames,
                includeRowId: false,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);

            using (var reader = new BulkEntityDataReader(fieldSet.Fields, chunk))
            {
                await WriteToServerAsync(
                    operationContext.Context,
                    operationContext,
                    $"[{tempTableName}]",
                    stagingColumnNames,
                    reader,
                    options,
                    forceKeepIdentity: true,
                    cancellationToken
                ).ConfigureAwait(false);
            }

            var joinSql = BuildMatchCondition("t", "s", matchColumns);
            var sql =
                $"DELETE t FROM {mapping.QualifiedTableName} AS t " +
                $"INNER JOIN [{tempTableName}] AS s ON {joinSql};";

            using var command = CreateCommand(operationContext, sql, options.CommandTimeout);
            return await command
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await DropTempTableAsync(
                operationContext,
                tempTableName,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);
        }
    }

    private static async Task<AbpBulkMergeResult> MergeChunkAsync(
        BulkOperationContext operationContext,
        BulkTableMapping mapping,
        IReadOnlyList<BulkColumnMapping> matchColumns,
        IReadOnlyList<BulkColumnMapping> insertColumns,
        IReadOnlyList<BulkColumnMapping> updateColumns,
        IReadOnlyList<BulkColumnMapping> generatedColumns,
        List<object> chunk,
        AbpBulkOptions options,
        Action<object>? prepareEntity,
        CancellationToken cancellationToken)
    {
        var tempTableName = CreateTempTableName();
        var stagingColumns = SelectMappingColumns(
            mapping,
            matchColumns
                .Concat(insertColumns)
                .Concat(updateColumns)
                .ToList()
        );
        var fieldSet = BuildFieldSet(
            stagingColumns,
            insertColumns.Count > 0
                ? mapping.Conditions
                : Array.Empty<BulkConditionMapping>()
        );
        var stagingColumnNames = fieldSet.ColumnNames;

        try
        {
            await CreateTempTableAsync(
                operationContext,
                mapping.QualifiedTableName,
                tempTableName,
                stagingColumnNames,
                includeRowId: true,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);

            using (var reader = new BulkEntityDataReader(
                fieldSet.Fields,
                chunk,
                prepareEntity,
                includeRowId: true
            ))
            {
                var destinationColumns = new List<string>(stagingColumnNames)
                {
                    BulkEntityDataReader.InternalRowIdColumnName
                };
                await WriteToServerAsync(
                    operationContext.Context,
                    operationContext,
                    $"[{tempTableName}]",
                    destinationColumns,
                    reader,
                    options,
                    forceKeepIdentity: true,
                    cancellationToken
                ).ConfigureAwait(false);
            }

            var onSql = BuildMatchCondition("t", "s", matchColumns);
            var mergeClauses = new List<string>();
            if (updateColumns.Count > 0)
            {
                mergeClauses.Add(
                    "WHEN MATCHED THEN UPDATE SET " +
                    string.Join(
                        ", ",
                        updateColumns.Select(c =>
                            $"t.{QuoteIdentifier(c.ColumnName)} = s.{QuoteIdentifier(c.ColumnName)}"
                        )
                    )
                );
            }

            if (insertColumns.Count > 0)
            {
                var insertColumnNames = insertColumns
                    .Select(c => c.ColumnName)
                    .Concat(mapping.Conditions.Select(c => c.ColumnName))
                    .ToList();
                mergeClauses.Add(
                    $"WHEN NOT MATCHED THEN INSERT ({string.Join(", ", insertColumnNames.Select(QuoteIdentifier))}) " +
                    $"VALUES ({string.Join(", ", insertColumnNames.Select(c => $"s.{QuoteIdentifier(c)}"))})"
                );
            }

            if (mergeClauses.Count == 0)
            {
                throw new AbpException(
                    $"No columns were selected for bulk merge of entity '{mapping.EntityType.FullName}'."
                );
            }

            var mapGenerated = options.MapGeneratedValues && generatedColumns.Count > 0;
            var outputColumns = new List<string>
            {
                "$action",
                $"s.{QuoteIdentifier(BulkEntityDataReader.InternalRowIdColumnName)}"
            };
            if (mapGenerated)
            {
                outputColumns.AddRange(
                    generatedColumns.Select(c => $"inserted.{QuoteIdentifier(c.ColumnName)}")
                );
            }

            var mergeSql =
                $"MERGE {mapping.QualifiedTableName} AS t " +
                $"USING [{tempTableName}] AS s ON {onSql} " +
                string.Join(" ", mergeClauses) +
                $" OUTPUT {string.Join(", ", outputColumns)};";

            var identityInsertToggled = false;
            try
            {
                if (options.KeepIdentity && mapping.HasIdentity)
                {
                    await SetIdentityInsertAsync(
                        operationContext,
                        mapping.QualifiedTableName,
                        true,
                        options.CommandTimeout,
                        cancellationToken
                    ).ConfigureAwait(false);
                    identityInsertToggled = true;
                }

                var result = new AbpBulkMergeResult();
                using (var command = CreateCommand(operationContext, mergeSql, options.CommandTimeout))
                using (var reader = await command
                    .ExecuteReaderAsync(cancellationToken)
                    .ConfigureAwait(false))
                {
                    while (reader.Read())
                    {
                        var action = Convert.ToString(
                            reader.GetValue(0),
                            CultureInfo.InvariantCulture
                        );
                        if (string.Equals(action, "INSERT", StringComparison.OrdinalIgnoreCase))
                        {
                            result.RowsInserted++;
                        }
                        else if (string.Equals(action, "UPDATE", StringComparison.OrdinalIgnoreCase))
                        {
                            result.RowsUpdated++;
                        }

                        result.RowsAffected++;

                        if (mapGenerated)
                        {
                            var rowId = Convert.ToInt64(
                                reader.GetValue(1),
                                CultureInfo.InvariantCulture
                            );
                            var entity = chunk[checked((int)rowId - 1)];
                            for (var i = 0; i < generatedColumns.Count; i++)
                            {
                                SetEntityValue(
                                    generatedColumns[i],
                                    entity,
                                    reader.GetValue(i + 2)
                                );
                            }
                        }
                    }
                }

                return result;
            }
            finally
            {
                if (identityInsertToggled)
                {
                    await SetIdentityInsertAsync(
                        operationContext,
                        mapping.QualifiedTableName,
                        false,
                        options.CommandTimeout,
                        cancellationToken
                    ).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            await DropTempTableAsync(
                operationContext,
                tempTableName,
                options.CommandTimeout,
                cancellationToken
            ).ConfigureAwait(false);
        }
    }

    private static List<BulkColumnMapping> GetInsertColumns(
        BulkTableMapping mapping,
        AbpBulkOptions options,
        BulkColumnSelection selection)
    {
        ValidateSelectionNames(mapping, selection.Include, nameof(BulkColumnSelection.Include));
        ValidateSelectionNames(mapping, selection.Ignore, nameof(BulkColumnSelection.Ignore));
        ValidateMatchColumnsNotIgnored(mapping, selection.Ignore, mapping.KeyColumns);

        return mapping.Columns
            .Where(c =>
                !c.IsStoreGeneratedComputed &&
                (options.KeepIdentity || !c.IsStoreGeneratedIdentity)
            )
            .Where(c =>
                selection.Include == null || selection.Include.Contains(c.PropertyName)
            )
            .Where(c =>
                selection.Ignore == null || !selection.Ignore.Contains(c.PropertyName)
            )
            .ToList();
    }

    private static List<BulkColumnMapping> GetMatchColumns(
        BulkTableMapping mapping,
        HashSet<string>? matchProperties)
    {
        if (matchProperties == null)
        {
            return mapping.KeyColumns.ToList();
        }

        ValidateSelectionNames(mapping, matchProperties, nameof(BulkColumnSelection.Match));
        var columns = mapping.Columns
            .Where(c => matchProperties.Contains(c.PropertyName))
            .ToList();

        if (columns.Count == 0)
        {
            throw new AbpException(
                $"No columns were selected for matching entity '{mapping.EntityType.FullName}'."
            );
        }

        return columns;
    }

    private static void ValidateMatchColumnsNotIgnored(
        BulkTableMapping mapping,
        HashSet<string>? ignoredProperties,
        IReadOnlyList<BulkColumnMapping> keyOrMatchColumns)
    {
        if (ignoredProperties == null)
        {
            return;
        }

        foreach (var column in keyOrMatchColumns)
        {
            if (ignoredProperties.Contains(column.PropertyName))
            {
                throw new AbpException(
                    $"Key/match column '{column.PropertyName}' cannot be ignored for bulk operations on entity '{mapping.EntityType.FullName}'."
                );
            }
        }
    }

    private static void ValidateSelectionNames(
        BulkTableMapping mapping,
        HashSet<string>? names,
        string optionName)
    {
        if (names == null)
        {
            return;
        }

        foreach (var name in names)
        {
            if (!mapping.Columns.Any(c => c.PropertyName == name))
            {
                throw new AbpException(
                    $"Property '{name}' in {optionName} is not a mapped scalar property of entity '{mapping.EntityType.FullName}'."
                );
            }
        }
    }

    private static List<BulkColumnMapping> SelectMappingColumns(
        BulkTableMapping mapping,
        IEnumerable<BulkColumnMapping> selectedColumns)
    {
        var selectedNames = new HashSet<string>(
            selectedColumns.Select(c => c.PropertyName),
            StringComparer.Ordinal
        );
        return mapping.Columns
            .Where(c => selectedNames.Contains(c.PropertyName))
            .ToList();
    }

    private static InsertFieldSet BuildFieldSet(
        IReadOnlyList<BulkColumnMapping> columns,
        IReadOnlyList<BulkConditionMapping> conditions)
    {
        var columnNames = new List<string>(columns.Count + conditions.Count);
        var fields = new List<BulkField>(columns.Count + conditions.Count);
        foreach (var column in columns)
        {
            columnNames.Add(column.ColumnName);
            fields.Add(new BulkField(column.PropertyName, column.PropertyType, column.Getter));
        }

        foreach (var condition in conditions)
        {
            columnNames.Add(condition.ColumnName);
            fields.Add(
                new BulkField(
                    condition.ColumnName,
                    typeof(object),
                    _ => condition.Value ?? DBNull.Value
                )
            );
        }

        return new InsertFieldSet(columnNames, fields);
    }

    private static Action<object>? GetPrepareEntityAction(
        DbContext context,
        BulkOperationKind kind,
        bool applyAbpConcepts)
    {
        if (!applyAbpConcepts || !(context is IAbpBulkDbContext abpBulkDbContext))
        {
            return null;
        }

        switch (kind)
        {
            case BulkOperationKind.Insert:
                return abpBulkDbContext.PrepareEntityForBulkInsert;
            case BulkOperationKind.Update:
                return abpBulkDbContext.PrepareEntityForBulkUpdate;
            case BulkOperationKind.Merge:
                return abpBulkDbContext.PrepareEntityForBulkMerge;
            default:
                return null;
        }
    }

    private static async Task WriteToServerAsync(
        DbContext context,
        BulkOperationContext operationContext,
        string destinationTableName,
        IReadOnlyList<string> destinationColumns,
        BulkEntityDataReader reader,
        AbpBulkOptions options,
        bool forceKeepIdentity,
        CancellationToken cancellationToken)
    {
        var bulkCopyOptions = SqlBulkCopyOptions.Default;
        if (options.CheckConstraints)
        {
            bulkCopyOptions |= SqlBulkCopyOptions.CheckConstraints;
        }

        if (options.FireTriggers)
        {
            bulkCopyOptions |= SqlBulkCopyOptions.FireTriggers;
        }

        if (options.KeepNulls)
        {
            bulkCopyOptions |= SqlBulkCopyOptions.KeepNulls;
        }

        if (options.TableLock)
        {
            bulkCopyOptions |= SqlBulkCopyOptions.TableLock;
        }

        if (forceKeepIdentity || options.KeepIdentity)
        {
            bulkCopyOptions |= SqlBulkCopyOptions.KeepIdentity;
        }

        using var sqlBulkCopy = new SqlBulkCopy(
            operationContext.SqlConnection,
            bulkCopyOptions,
            operationContext.Transaction as SqlTransaction
        )
        {
            DestinationTableName = destinationTableName,
            BatchSize = options.BatchSize,
            BulkCopyTimeout = GetCommandTimeout(context, options.CommandTimeout),
            EnableStreaming = true
        };

        for (var i = 0; i < destinationColumns.Count; i++)
        {
            sqlBulkCopy.ColumnMappings.Add(i, destinationColumns[i]);
        }

        await sqlBulkCopy
            .WriteToServerAsync(reader, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task CreateTempTableAsync(
        BulkOperationContext operationContext,
        string sourceTableName,
        string tempTableName,
        IReadOnlyList<string> columns,
        bool includeRowId,
        int? commandTimeout,
        CancellationToken cancellationToken)
    {
        var selectColumns = string.Join(", ", columns.Select(QuoteIdentifier));
        if (includeRowId)
        {
            selectColumns +=
                $", CAST(NULL AS BIGINT) AS {QuoteIdentifier(BulkEntityDataReader.InternalRowIdColumnName)}";
        }

        var sql =
            $"SELECT TOP (0) {selectColumns} INTO [{tempTableName}] FROM {sourceTableName};";
        using var command = CreateCommand(operationContext, sql, commandTimeout);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task DropTempTableAsync(
        BulkOperationContext operationContext,
        string tempTableName,
        int? commandTimeout,
        CancellationToken cancellationToken)
    {
        if (operationContext.SqlConnection.State != ConnectionState.Open)
        {
            return;
        }

        try
        {
            var sql =
                $"IF OBJECT_ID('tempdb..[{tempTableName}]') IS NOT NULL DROP TABLE [{tempTableName}];";
            using var command = CreateCommand(operationContext, sql, commandTimeout);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // The local temp table is also dropped when the connection closes.
        }
    }

    private static async Task SetIdentityInsertAsync(
        BulkOperationContext operationContext,
        string tableName,
        bool enabled,
        int? commandTimeout,
        CancellationToken cancellationToken)
    {
        var sql = $"SET IDENTITY_INSERT {tableName} {(enabled ? "ON" : "OFF")};";
        using var command = CreateCommand(operationContext, sql, commandTimeout);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static SqlCommand CreateCommand(
        BulkOperationContext operationContext,
        string sql,
        int? commandTimeout)
    {
        var command = operationContext.SqlConnection.CreateCommand();
        command.Transaction = operationContext.Transaction as SqlTransaction;
        command.CommandText = sql;
        command.CommandTimeout = GetCommandTimeout(
            operationContext.Context,
            commandTimeout ?? operationContext.CommandTimeout
        );
        return command;
    }

    private static int GetCommandTimeout(DbContext context, int? commandTimeout)
    {
        return commandTimeout ?? context.Database.CommandTimeout ?? 30;
    }

    private static async Task<int> ProcessChunksAsync(
        IEnumerable<object> entities,
        int batchSize,
        Func<List<object>, Task<int>> processChunk)
    {
        using var enumerator = entities.GetEnumerator();
        var total = 0;
        while (true)
        {
            var chunk = new List<object>(batchSize);
            while (chunk.Count < batchSize && enumerator.MoveNext())
            {
                chunk.Add(enumerator.Current);
            }

            if (chunk.Count == 0)
            {
                break;
            }

            total += await processChunk(chunk).ConfigureAwait(false);
        }

        return total;
    }

    private static string BuildMatchCondition(
        string targetAlias,
        string sourceAlias,
        IReadOnlyList<BulkColumnMapping> matchColumns)
    {
        return string.Join(
            " AND ",
            matchColumns.Select(c =>
                $"(({targetAlias}.{QuoteIdentifier(c.ColumnName)} = {sourceAlias}.{QuoteIdentifier(c.ColumnName)}) " +
                $"OR ({targetAlias}.{QuoteIdentifier(c.ColumnName)} IS NULL AND {sourceAlias}.{QuoteIdentifier(c.ColumnName)} IS NULL))"
            )
        );
    }

    private static void SetEntityValue(
        BulkColumnMapping column,
        object entity,
        object value)
    {
        if (column.Setter == null)
        {
            return;
        }

        if (value == null || value == DBNull.Value)
        {
            if (column.PropertyType.IsValueType &&
                Nullable.GetUnderlyingType(column.PropertyType) == null)
            {
                return;
            }

            column.Setter(entity, null);
            return;
        }

        var targetType = Nullable.GetUnderlyingType(column.PropertyType) ?? column.PropertyType;
        if (!targetType.IsInstanceOfType(value))
        {
            if (targetType.IsEnum)
            {
                value = value is string enumText
                    ? Enum.Parse(targetType, enumText, ignoreCase: true)
                    : Enum.ToObject(
                        targetType,
                        Convert.ChangeType(
                            value,
                            Enum.GetUnderlyingType(targetType),
                            CultureInfo.InvariantCulture
                        )
                    );
            }
            else if (targetType == typeof(Guid) && value is string guidText)
            {
                value = Guid.Parse(guidText);
            }
            else
            {
                value = Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
            }
        }

        column.Setter(entity, value);
    }

    private static string QuoteIdentifier(string identifier)
    {
        return $"[{BulkTableMapping.Escape(identifier)}]";
    }

    private static string CreateTempTableName()
    {
        return $"#AbpBulk_{Guid.NewGuid():N}";
    }

    private static void ValidateOptions(AbpBulkOptions options)
    {
        if (options.BatchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options.BatchSize),
                "BatchSize must be greater than zero."
            );
        }
    }

    private sealed class InsertFieldSet
    {
        public List<string> ColumnNames { get; }

        public List<BulkField> Fields { get; }

        public InsertFieldSet(List<string> columnNames, List<BulkField> fields)
        {
            ColumnNames = columnNames;
            Fields = fields;
        }
    }
}
