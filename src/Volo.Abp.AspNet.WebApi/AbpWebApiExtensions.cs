using System;
using System.Linq;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Dispatcher;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Serialization;
using Owin;
using Volo.Abp.AspNet.Json;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.WebApi.Auditing;
using Volo.Abp.AspNet.WebApi.Authorization;
using Volo.Abp.AspNet.WebApi.Conventional;
using Volo.Abp.AspNet.WebApi.Controllers;
using Volo.Abp.AspNet.WebApi.DependencyInjection;
using Volo.Abp.AspNet.WebApi.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.Features;
using Volo.Abp.AspNet.WebApi.Results;
using Volo.Abp.AspNet.WebApi.Security.AntiForgery;
using Volo.Abp.AspNet.WebApi.Uow;
using Volo.Abp.AspNet.WebApi.Validation;

namespace Volo.Abp.AspNet.WebApi;

/// <summary>
/// Configuration extensions for wiring ABP into ASP.NET Web API 2 and OWIN.
/// </summary>
public static class AbpWebApiExtensions
{
    private const string ConfiguredPropertyKey = "abp.WebApiConfigured";

    /// <summary>
    /// Configures Web API 2 (<see cref="HttpConfiguration"/>) with ABP's dependency resolver,
    /// controller activator, conventional application service routing, JSON casing, and filters.
    /// </summary>
    public static HttpConfiguration UseAbp(
        this HttpConfiguration config,
        IServiceProvider serviceProvider)
    {
        Check.NotNull(config, nameof(config));
        Check.NotNull(serviceProvider, nameof(serviceProvider));

        if (config.Properties.ContainsKey(ConfiguredPropertyKey))
        {
            return config;
        }

        var owinContextAccessor = serviceProvider.GetRequiredService<IOwinContextAccessor>();
        config.DependencyResolver = new AbpWebApiDependencyResolver(serviceProvider, owinContextAccessor);
        config.Services.Replace(
            typeof(IHttpControllerActivator),
            serviceProvider.GetRequiredService<AbpWebApiControllerActivator>()
        );

        var options = serviceProvider.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        if (options.ConventionalControllers.ConventionalControllerSettings.Count > 0)
        {
            var registry = new ConventionalApiControllerRegistry(options.ConventionalControllers);
            var existingControllerSelector = config.Services.GetHttpControllerSelector();
            config.Services.Replace(
                typeof(IHttpControllerSelector),
                new AbpConventionalHttpControllerSelector(config, registry, existingControllerSelector)
            );

            var existingActionSelector = config.Services.GetActionSelector();
            config.Services.Replace(
                typeof(IHttpActionSelector),
                new AbpConventionalHttpActionSelector(existingActionSelector)
            );

            foreach (var setting in options.ConventionalControllers.ConventionalControllerSettings)
            {
                var rootPath = setting.RootPath.Trim('/');
                var routeName = $"AbpConventionalApi_{rootPath}";
                if (!config.Routes.ContainsKey(routeName))
                {
                    config.Routes.MapHttpRoute(
                        name: routeName,
                        routeTemplate: $"api/{rootPath}/{{controller}}/{{id}}",
                        defaults: new { rootPath, id = RouteParameter.Optional }
                    );
                }

                var namedActionRouteName = $"AbpConventionalApiAction_{rootPath}";
                if (!config.Routes.ContainsKey(namedActionRouteName))
                {
                    config.Routes.MapHttpRoute(
                        name: namedActionRouteName,
                        routeTemplate: $"api/{rootPath}/{{controller}}/{{action}}/{{id}}",
                        defaults: new { rootPath, id = RouteParameter.Optional }
                    );
                }
            }

            if (options.EnableLegacyDynamicApiRoute && !config.Routes.ContainsKey("AbpDynamicServiceApi"))
            {
                config.Routes.MapHttpRoute(
                    name: "AbpDynamicServiceApi",
                    routeTemplate: "api/services/{*serviceNameWithAction}"
                );
            }
        }

        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiAuthorizeFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiGlobalFeatureFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiFeatureFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiAntiForgeryFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiAuditFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiExtraPropertiesFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiValidationFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiUowFilter>());
        config.Filters.Add(serviceProvider.GetRequiredService<AbpApiExceptionFilter>());

        var aspNetOptions = serviceProvider.GetRequiredService<IOptions<AbpAspNetOptions>>().Value;
        if (!config.MessageHandlers.OfType<AbpApiResultWrapperHandler>().Any())
        {
            config.MessageHandlers.Add(
                new AbpApiResultWrapperHandler(config, aspNetOptions.UseLegacyAjaxResponse)
            );
        }

        config.Formatters.JsonFormatter.SerializerSettings.ContractResolver =
            new AbpJsonCamelCaseContractResolver();

        config.Properties[ConfiguredPropertyKey] = true;
        return config;
    }

    /// <summary>
    /// Configures Web API 2 with ABP and attaches it to the OWIN pipeline.
    /// </summary>
    public static IAppBuilder UseAbpWebApi(
        this IAppBuilder app,
        HttpConfiguration config)
    {
        Check.NotNull(app, nameof(app));
        Check.NotNull(config, nameof(config));

        if (!app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value) ||
            value is not AbpOwinBootstrapper bootstrapper ||
            !bootstrapper.IsInitialized)
        {
            var current = AbpOwinBootstrapper.Current;
            if (current == null || !current.IsInitialized)
            {
                throw new AbpInitializationException(
                    "ABP has not been initialized. Call app.UseAbp<TStartupModule>() or app.UseAbp() before UseAbpWebApi()."
                );
            }

            bootstrapper = current;
        }

        config.UseAbp(bootstrapper.ServiceProvider);
        return app.UseWebApi(config);
    }
}
