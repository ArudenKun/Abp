using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace Volo.Abp.AspNet.Cache.Method;

public static class AutoCacheRegistrationExtensions
{
    public static IServiceCollection AddAutoCache<TEntity>(this IServiceCollection services)
        where TEntity : class, IEntity
    {
        RegisterInvalidationHandler(services, typeof(TEntity));
        return services;
    }

    public static IServiceCollection AddAutoCache<TEntity, TKey>(
        this IServiceCollection services
    )
        where TEntity : class, IEntity<TKey>
    {
        RegisterInvalidationHandler(services, typeof(TEntity));
        return services;
    }

    public static IServiceCollection AddAutoCache(
        this IServiceCollection services,
        Type entityType
    )
    {
        RegisterInvalidationHandler(services, entityType);
        return services;
    }

    internal static void RegisterInvalidationHandler(
        IServiceCollection services,
        Type entityType
    )
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (entityType == null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        if (!typeof(IEntity).IsAssignableFrom(entityType))
        {
            throw new ArgumentException(
                $"Type {entityType.FullName} must implement {typeof(IEntity).FullName}.",
                nameof(entityType)
            );
        }

        var handlerType = typeof(AutoCacheInvalidationHandler<>).MakeGenericType(entityType);
        services.TryAdd(ServiceDescriptor.Transient(handlerType, handlerType));

        var eventType = typeof(EntityChangedEventData<>).MakeGenericType(entityType);
        var handlerInterface = typeof(ILocalEventHandler<>).MakeGenericType(eventType);
        services.TryAddEnumerable(
            ServiceDescriptor.Transient(handlerInterface, handlerType)
        );
    }
}
