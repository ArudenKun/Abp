using System;
using System.Data.Entity;
using System.Linq.Expressions;
using EntityFramework.DynamicFilters;

namespace Volo.Abp.EntityFramework.DataFilters;

/// <summary>
/// Registers Entity Framework 6 dynamic filters that are controlled through
/// modern ABP's ambient <see cref="Volo.Abp.Data.IDataFilter"/> service.
/// </summary>
public static class AbpDataFilterModelBuilderExtensions
{
    /// <summary>
    /// Adds a custom filter to entities assignable to <typeparamref name="TFilter"/>.
    /// The filter is enabled by default and can be disabled with
    /// <c>IDataFilter.Disable&lt;TFilter&gt;()</c>.
    /// </summary>
    public static void AddAbpDataFilter<TFilter>(
        this DbModelBuilder modelBuilder,
        string filterName,
        Expression<Func<TFilter, bool>> predicate)
        where TFilter : class
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));
        Check.NotNull(predicate, nameof(predicate));
        ValidateFilterName(filterName);

        modelBuilder.Filter<TFilter, bool>(filterName, predicate);
        EnableDataFilter<TFilter>(modelBuilder, filterName);
    }

    /// <summary>
    /// Adds a parameterized custom filter to entities assignable to
    /// <typeparamref name="TFilter"/>. The parameter value is evaluated on each query.
    /// </summary>
    public static void AddAbpDataFilter<TFilter, TParameter>(
        this DbModelBuilder modelBuilder,
        string filterName,
        Expression<Func<TFilter, TParameter, bool>> predicate,
        Func<TParameter> parameterValue)
        where TFilter : class
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));
        Check.NotNull(predicate, nameof(predicate));
        Check.NotNull(parameterValue, nameof(parameterValue));
        ValidateFilterName(filterName);

        modelBuilder.Filter<TFilter, TParameter>(filterName, predicate, parameterValue);
        EnableDataFilter<TFilter>(modelBuilder, filterName);
    }

    /// <summary>
    /// Adds a parameterized custom filter whose parameter value is read from the
    /// current <typeparamref name="TContext"/> instance on each query.
    /// </summary>
    public static void AddAbpDataFilter<TFilter, TContext, TParameter>(
        this DbModelBuilder modelBuilder,
        string filterName,
        Expression<Func<TFilter, TParameter, bool>> predicate,
        Func<TContext, TParameter> parameterValue)
        where TFilter : class
        where TContext : DbContext
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));
        Check.NotNull(predicate, nameof(predicate));
        Check.NotNull(parameterValue, nameof(parameterValue));
        ValidateFilterName(filterName);

        modelBuilder.Filter<TFilter, TContext, TParameter>(
            filterName,
            predicate,
            parameterValue
        );
        EnableDataFilter<TFilter>(modelBuilder, filterName);
    }

    internal static void EnableDataFilter<TFilter>(
        DbModelBuilder modelBuilder,
        string filterName)
        where TFilter : class
    {
        modelBuilder.EnableFilter<DbContext>(
            filterName,
            context =>
                context is IAbpDataFilterContext abpContext
                && abpContext.IsDataFilterEnabled<TFilter>()
        );
    }

    private static void ValidateFilterName(string filterName)
    {
        if (string.IsNullOrWhiteSpace(filterName))
        {
            throw new ArgumentException(
                "The filter name cannot be null, empty, or whitespace.",
                nameof(filterName)
            );
        }
    }
}
