using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain;
using Volo.Abp.DynamicProxy;
using Volo.Abp.Modularity;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Cache.Method;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpCachingModule),
    typeof(AbpDddDomainModule),
    typeof(AbpUsersDomainModule)
)]
public class AbpAspNetCacheMethodModule : AbpModule
{
    private readonly object _sync = new object();
    private readonly HashSet<Type> _entityTypes = new HashSet<Type>();

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.OnRegistered(registration =>
        {
            var implementationType = registration.ImplementationType;
            if (implementationType == null)
            {
                return;
            }

            var attributes = AutoCacheAttributeHelper.GetCacheAttributes(implementationType);
            if (attributes.Count == 0)
            {
                return;
            }

            if (!DynamicProxyIgnoreTypes.Contains(implementationType))
            {
                registration.Interceptors.TryAdd<AutoCacheInterceptor>();
            }

            lock (_sync)
            {
                AddEntityTypes(attributes);
            }
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;
        services.TryAddSingleton<IAutoCacheKeyStore, InMemoryAutoCacheKeyStore>();
        services.TryAddSingleton<IAutoCacheMetrics, AutoCacheMetrics>();
        services.TryAddTransient<AutoCacheStorage>();
        services.TryAddTransient<AutoCacheInvalidator>();
        services.TryAddTransient<AutoCacheManager>();
        services.TryAddTransient<IAutoCacheManager>(provider =>
            provider.GetRequiredService<AutoCacheManager>()
        );
        services.TryAddTransient<AutoCacheInterceptor>();
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        var entityTypes = new HashSet<Type>();
        lock (_sync)
        {
            entityTypes.UnionWith(_entityTypes);
        }

        foreach (var descriptor in context.Services.ToArray())
        {
            if (descriptor.ImplementationType == null)
            {
                continue;
            }

            var attributes = AutoCacheAttributeHelper.GetCacheAttributes(
                descriptor.ImplementationType
            );
            foreach (var attribute in attributes)
            {
                foreach (var entityType in attribute.InvalidateOnEntities ?? Array.Empty<Type>())
                {
                    entityTypes.Add(entityType);
                }
            }
        }

        foreach (var entityType in entityTypes)
        {
            AutoCacheRegistrationExtensions.RegisterInvalidationHandler(
                context.Services,
                entityType
            );
        }
    }

    private void AddEntityTypes(IEnumerable<CacheAttribute> attributes)
    {
        foreach (var attribute in attributes)
        {
            foreach (var entityType in attribute.InvalidateOnEntities ?? Array.Empty<Type>())
            {
                _entityTypes.Add(entityType);
            }
        }
    }
}
