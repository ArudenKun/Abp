using System;
using System.Data.Entity;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework6.Repositories;

namespace Volo.Abp.EntityFramework6.DependencyInjection;

/// <summary>
/// Options for registering an EF6 <see cref="DbContext"/> and its default ABP repositories.
/// </summary>
public class AbpEf6DbContextRegistrationOptions
{
    public bool DefaultRepositoriesEnabled { get; private set; }

    public bool IncludeAllEntitiesForDefaultRepositories { get; private set; }

    public AbpEf6DbContextRegistrationOptions AddDefaultRepositories(bool includeAllEntities = false)
    {
        DefaultRepositoriesEnabled = true;
        IncludeAllEntitiesForDefaultRepositories = includeAllEntities;
        return this;
    }
}

public static class AbpEf6ServiceCollectionExtensions
{
    public static IServiceCollection AddAbpDbContext<TDbContext>(
        this IServiceCollection services,
        Action<AbpEf6DbContextRegistrationOptions>? optionsBuilder = null)
        where TDbContext : DbContext
    {
        Check.NotNull(services, nameof(services));

        services.TryAddTransient<TDbContext>();

        var options = new AbpEf6DbContextRegistrationOptions();
        optionsBuilder?.Invoke(options);

        if (options.DefaultRepositoriesEnabled)
        {
            RegisterDefaultRepositories<TDbContext>(services, options.IncludeAllEntitiesForDefaultRepositories);
        }

        return services;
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
                var repoInterface = typeof(IRepository<>).MakeGenericType(entityType);
                var repoImpl = typeof(Ef6Repository<,>).MakeGenericType(typeof(TDbContext), entityType);
                services.TryAddTransient(repoInterface, repoImpl);
            }
            else
            {
                var repoInterface = typeof(IRepository<,>).MakeGenericType(entityType, keyType);
                var basicRepoInterface = typeof(IRepository<>).MakeGenericType(entityType);
                var repoImpl = typeof(Ef6Repository<,,>).MakeGenericType(typeof(TDbContext), entityType, keyType);
                services.TryAddTransient(repoInterface, repoImpl);
                services.TryAddTransient(basicRepoInterface, repoImpl);
            }
        }
    }
}
