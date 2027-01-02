using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Dispatcher;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.DependencyInjection;

namespace Volo.Abp.AspNet.WebApi.Conventional;

/// <summary>
/// Resolves conventional <see cref="IApplicationService"/> controllers when no explicit
/// <see cref="ApiController"/> matches the request.
/// </summary>
public class AbpConventionalHttpControllerSelector : IHttpControllerSelector
{
    private readonly HttpConfiguration _configuration;
    private readonly ConventionalApiControllerRegistry _registry;
    private readonly IHttpControllerSelector _innerSelector;

    public AbpConventionalHttpControllerSelector(
        HttpConfiguration configuration,
        ConventionalApiControllerRegistry registry,
        IHttpControllerSelector innerSelector)
    {
        _configuration = Check.NotNull(configuration, nameof(configuration));
        _registry = Check.NotNull(registry, nameof(registry));
        _innerSelector = Check.NotNull(innerSelector, nameof(innerSelector));
    }

    public HttpControllerDescriptor SelectController(HttpRequestMessage request)
    {
        var routeData = request.GetRouteData();

        if (routeData != null &&
            routeData.Values.TryGetValue("serviceNameWithAction", out var serviceNameWithActionObj) &&
            serviceNameWithActionObj is string serviceNameWithAction)
        {
            var segments = serviceNameWithAction
                .Trim()
                .Trim('/')
                .Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length >= 3)
            {
                var legacyActionName = segments[segments.Length - 1];
                var legacyControllerName = segments[segments.Length - 2];
                var legacyRootPath = string.Join("/", segments.Take(segments.Length - 2));

                if (_registry.TryGetEntry(legacyRootPath, legacyControllerName, out var legacyEntry))
                {
                    routeData.Values["rootPath"] = legacyRootPath;
                    routeData.Values["controller"] = legacyControllerName;
                    routeData.Values["action"] = legacyActionName;
                    return new ConventionalHttpControllerDescriptor(_configuration, legacyEntry);
                }
            }
        }

        if (routeData != null &&
            routeData.Values.TryGetValue("rootPath", out var rootPathObj) &&
            routeData.Values.TryGetValue("controller", out var controllerObj) &&
            rootPathObj is string rootPath &&
            controllerObj is string controllerName &&
            _registry.TryGetEntry(rootPath, controllerName, out var entry))
        {
            return new ConventionalHttpControllerDescriptor(_configuration, entry);
        }

        return _innerSelector.SelectController(request);
    }

    public IDictionary<string, HttpControllerDescriptor> GetControllerMapping()
    {
        var mapping = new Dictionary<string, HttpControllerDescriptor>(
            _innerSelector.GetControllerMapping(),
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var entry in _registry.GetAllEntries())
        {
            if (!mapping.ContainsKey(entry.ControllerName))
            {
                mapping[entry.ControllerName] = new ConventionalHttpControllerDescriptor(_configuration, entry);
            }
        }

        return mapping;
    }
}

public sealed class ConventionalHttpControllerDescriptor : HttpControllerDescriptor
{
    public ConventionalControllerEntry Entry { get; }

    public ConventionalHttpControllerDescriptor(
        HttpConfiguration configuration,
        ConventionalControllerEntry entry)
        : base(configuration, entry.ControllerName, entry.ServiceType)
    {
        Entry = entry;
    }

    public override IHttpController CreateController(HttpRequestMessage request)
    {
        var scope = request.GetDependencyScope();
        var service = scope?.GetService(Entry.ServiceType);
        if (service == null)
        {
            var accessor = Configuration.DependencyResolver.GetService(typeof(AbpWebApiServiceProviderAccessor))
                as AbpWebApiServiceProviderAccessor;
            var provider = accessor?.GetServiceProvider(request);
            service = provider != null
                ? ActivatorUtilities.GetServiceOrCreateInstance(provider, Entry.ServiceType)
                : Activator.CreateInstance(Entry.ServiceType);

            if (service != null && provider != null)
            {
                provider.InjectAbpProperties(service);
            }
        }

        return new ConventionalApiControllerHost(service!);
    }
}
