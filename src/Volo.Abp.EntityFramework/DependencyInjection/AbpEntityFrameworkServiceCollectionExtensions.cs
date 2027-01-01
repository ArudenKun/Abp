using System;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.Threading;

namespace Volo.Abp.EntityFramework.DependencyInjection;

/// <summary>
/// Options for registering an EF6 <see cref="DbContext"/> and its default ABP repositories.
/// </summary>
public class AbpDbContextRegistrationOptions
{
    public bool DefaultRepositoriesEnabled { get; private set; }

    public bool IncludeAllEntitiesForDefaultRepositories { get; private set; }

    public bool UseSqlServerEnabled { get; private set; }

    public string? ConnectionStringName { get; private set; }

    public AbpDbContextRegistrationOptions AddDefaultRepositories(bool includeAllEntities = false)
    {
        DefaultRepositoriesEnabled = true;
        IncludeAllEntitiesForDefaultRepositories = includeAllEntities;
        return this;
    }

    /// <summary>
    /// Registers the DbContext using the SQL Server connection string resolved through
    /// ABP's <see cref="IConnectionStringResolver"/>. Uses the "Default" connection string
    /// unless a specific connection string name is provided.
    /// </summary>
    public AbpDbContextRegistrationOptions UseSqlServer(string? connectionStringName = null)
    {
        UseSqlServerEnabled = true;
        ConnectionStringName = connectionStringName;
        return this;
    }
}

public static class AbpEntityFrameworkServiceCollectionExtensions
{
    public static IServiceCollection AddAbpDbContext<TDbContext>(
        this IServiceCollection services,
        Action<AbpDbContextRegistrationOptions>? optionsBuilder = null)
        where TDbContext : DbContext
    {
        Check.NotNull(services, nameof(services));

        var options = new AbpDbContextRegistrationOptions();
        optionsBuilder?.Invoke(options);

        if (options.UseSqlServerEnabled)
        {
            RegisterSqlServerDbContext<TDbContext>(services, options.ConnectionStringName);
        }
        else
        {
            services.TryAddTransient<TDbContext>();
        }

        if (options.DefaultRepositoriesEnabled)
        {
            RegisterDefaultRepositories<TDbContext>(services, options.IncludeAllEntitiesForDefaultRepositories);
        }

        return services;
    }

    private static void RegisterSqlServerDbContext<TDbContext>(
        IServiceCollection services,
        string? connectionStringName
    )
        where TDbContext : DbContext
    {
        var stringConstructor = typeof(TDbContext).GetConstructor(new[] { typeof(string) });
        if (stringConstructor == null)
        {
            throw new AbpException(
                $"DbContext '{typeof(TDbContext).FullName}' must have a constructor accepting a connection string (string nameOrConnectionString) to use UseSqlServer()."
            );
        }

        var effectiveConnectionStringName = connectionStringName;
        if (string.IsNullOrWhiteSpace(effectiveConnectionStringName))
        {
            effectiveConnectionStringName = typeof(TDbContext)
                .GetCustomAttribute<ConnectionStringNameAttribute>(inherit: true)
                ?.Name;
        }

        services.TryAddTransient<TDbContext>(serviceProvider =>
        {
            var resolver = serviceProvider.GetRequiredService<IConnectionStringResolver>();
            var connectionString = AsyncHelper.RunSync(() =>
                resolver.ResolveAsync(effectiveConnectionStringName)
            );

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new AbpException(
                    $"Could not resolve a connection string for DbContext '{typeof(TDbContext).FullName}'. "
                    + $"Configure ConnectionStrings:{(effectiveConnectionStringName ?? ConnectionStrings.DefaultConnectionStringName)}."
                );
            }

            return (TDbContext)stringConstructor.Invoke(new object[] { connectionString! });
        });
    }

    private static void RegisterDefaultRepositories<TDbContext>(
        IServiceCollection services,
        bool includeAllEntities)
        where TDbContext : DbContext
    {
        var entityTypes = typeof(TDbContext)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p =>
                p.PropertyType.IsGenericType &&
                p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .Where(t => typeof(IEntity).IsAssignableFrom(t));

        foreach (var entityType in entityTypes)
        {
            if (!includeAllEntities && !typeof(IAggregateRoot).IsAssignableFrom(entityType))
            {
                continue;
            }

            var keyType = EntityHelper.FindPrimaryKeyType(entityType);
            if (keyType == null)
            {
                var repoImpl = typeof(EfRepository<,>).MakeGenericType(typeof(TDbContext), entityType);
                RegisterRepositoryInterfaces(services, repoImpl, entityType);
            }
            else
            {
                var repoImpl = typeof(EfRepository<,,>).MakeGenericType(typeof(TDbContext), entityType, keyType);
                RegisterRepositoryInterfaces(services, repoImpl, entityType);
                RegisterRepositoryInterfaces(services, repoImpl, entityType, keyType);
            }
        }
    }

    private static void RegisterRepositoryInterfaces(
        IServiceCollection services,
        Type implementationType,
        params Type[] genericArguments)
    {
        if (genericArguments.Length == 1)
        {
            services.TryAddTransient(
                typeof(IRepository<>).MakeGenericType(genericArguments),
                implementationType
            );
            services.TryAddTransient(
                typeof(IReadOnlyRepository<>).MakeGenericType(genericArguments),
                implementationType
            );
            services.TryAddTransient(
                typeof(IReadOnlyBasicRepository<>).MakeGenericType(genericArguments),
                implementationType
            );
            services.TryAddTransient(
                typeof(IBasicRepository<>).MakeGenericType(genericArguments),
                implementationType
            );
            return;
        }

        services.TryAddTransient(
            typeof(IRepository<,>).MakeGenericType(genericArguments),
            implementationType
        );
        services.TryAddTransient(
            typeof(IReadOnlyRepository<,>).MakeGenericType(genericArguments),
            implementationType
        );
        services.TryAddTransient(
            typeof(IReadOnlyBasicRepository<,>).MakeGenericType(genericArguments),
            implementationType
        );
        services.TryAddTransient(
            typeof(IBasicRepository<,>).MakeGenericType(genericArguments),
            implementationType
        );
    }
}
