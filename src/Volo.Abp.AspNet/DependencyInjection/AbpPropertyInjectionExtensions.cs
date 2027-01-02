using System;
using System.Collections.Concurrent;
using System.Reflection;
using Autofac.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.DependencyInjection;

/// <summary>
/// Centralized fallback property injection for ABP objects activated outside the DI container
/// (MVC/Web API fallback controllers, factory-created EF6 DbContexts, SignalR hubs and similar).
/// </summary>
public static class AbpPropertyInjectionExtensions
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertiesByType =
        new ConcurrentDictionary<Type, PropertyInfo[]>();

    /// <summary>
    /// Injects unset properties from <paramref name="serviceProvider"/> using the registered
    /// <see cref="IInjectPropertiesService"/>, then ensures ABP's lazy service provider and
    /// <see cref="IServiceProvider"/> properties are populated for providers that do not
    /// perform property injection themselves.
    /// </summary>
    public static T InjectAbpProperties<T>(this IServiceProvider serviceProvider, T instance)
        where T : notnull
    {
        Check.NotNull(serviceProvider, nameof(serviceProvider));
        Check.NotNull(instance, nameof(instance));

        var injectPropertiesService = serviceProvider.GetService<IInjectPropertiesService>();
        if (injectPropertiesService != null &&
            (injectPropertiesService is not AutoFacInjectPropertiesService ||
             serviceProvider is AutofacServiceProvider))
        {
            injectPropertiesService.InjectUnsetProperties(instance);
        }

        // NullInjectPropertiesService / non-Autofac providers do not populate ABP's own
        // properties. Populate only unset values so existing constructor/factory values win.
        EnsureLazyServiceProvider(instance, serviceProvider);
        EnsureServiceProvider(instance, serviceProvider);

        return instance;
    }

    private static void EnsureLazyServiceProvider<T>(T instance, IServiceProvider serviceProvider)
        where T : notnull
    {
        var property = GetWritableProperty(instance.GetType(), "LazyServiceProvider");
        if (property == null || property.GetValue(instance) != null)
        {
            return;
        }

        if (!property.PropertyType.IsAssignableFrom(typeof(IAbpLazyServiceProvider)) &&
            !property.PropertyType.IsAssignableFrom(typeof(AbpLazyServiceProvider)))
        {
            return;
        }

        var lazyServiceProvider = serviceProvider.GetService<IAbpLazyServiceProvider>()
            ?? new AbpLazyServiceProvider(serviceProvider);

        if (property.PropertyType.IsInstanceOfType(lazyServiceProvider))
        {
            property.SetValue(instance, lazyServiceProvider);
        }
    }

    private static void EnsureServiceProvider<T>(T instance, IServiceProvider serviceProvider)
        where T : notnull
    {
        var property = GetWritableProperty(instance.GetType(), "ServiceProvider");
        if (property == null ||
            property.GetValue(instance) != null ||
            !property.PropertyType.IsInstanceOfType(serviceProvider))
        {
            return;
        }

        property.SetValue(instance, serviceProvider);
    }

    private static PropertyInfo? GetWritableProperty(Type type, string name)
    {
        var properties = PropertiesByType.GetOrAdd(
            type,
            t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public)
        );

        foreach (var property in properties)
        {
            if (string.Equals(property.Name, name, StringComparison.Ordinal) &&
                property.CanRead &&
                property.CanWrite &&
                property.GetMethod != null &&
                property.GetMethod.IsPublic &&
                property.SetMethod != null &&
                property.SetMethod.IsPublic &&
                property.GetIndexParameters().Length == 0)
            {
                return property;
            }
        }

        return null;
    }
}
