using System;
using System.Linq.Expressions;

namespace Volo.Abp.EntityFramework;

public class AbpBulkOptions
{
    public int BatchSize { get; set; } = 2000;

    public int? CommandTimeout { get; set; }

    public bool UseTransaction { get; set; } = true;

    public bool KeepNulls { get; set; }

    public bool CheckConstraints { get; set; }

    public bool FireTriggers { get; set; }

    public bool TableLock { get; set; }

    public bool KeepIdentity { get; set; }

    public bool MapGeneratedValues { get; set; } = true;
}

public class AbpBulkInsertOptions<TEntity> : AbpBulkOptions
    where TEntity : class
{
    public Expression<Func<TEntity, object?>>? IncludeColumns { get; set; }

    public Expression<Func<TEntity, object?>>? IgnoreColumns { get; set; }
}

public class AbpBulkUpdateOptions<TEntity> : AbpBulkOptions
    where TEntity : class
{
    public Expression<Func<TEntity, object?>>? IncludeColumns { get; set; }

    public Expression<Func<TEntity, object?>>? IgnoreColumns { get; set; }

    public Expression<Func<TEntity, object?>>? MatchColumns { get; set; }
}

public class AbpBulkMergeOptions<TEntity> : AbpBulkOptions
    where TEntity : class
{
    public Expression<Func<TEntity, object?>>? IgnoreColumnsOnInsert { get; set; }

    public Expression<Func<TEntity, object?>>? IgnoreColumnsOnUpdate { get; set; }

    public Expression<Func<TEntity, object?>>? MatchColumns { get; set; }
}

public class AbpBulkDeleteOptions<TEntity> : AbpBulkOptions
    where TEntity : class
{
    public Expression<Func<TEntity, object?>>? MatchColumns { get; set; }
}

public class AbpBulkSaveChangesOptions : AbpBulkOptions
{
    public bool AcceptAllChangesOnSuccess { get; set; } = true;
}

public class AbpBulkMergeResult
{
    public int RowsAffected { get; set; }

    public int RowsInserted { get; set; }

    public int RowsUpdated { get; set; }
}
