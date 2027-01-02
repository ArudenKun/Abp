using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Mvc.Auditing;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Features;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.ObjectExtending;
using Volo.Abp.AspNet.Mvc.Security.AntiForgery;
using Volo.Abp.AspNet.Mvc.Uow;
using Volo.Abp.AspNet.Mvc.Validation;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc;

/// <summary>
/// Registers the ABP MVC controller factory and global filters in ASP.NET MVC's static
/// <see cref="ControllerBuilder"/> / <see cref="GlobalFilters"/> APIs and restores them on shutdown.
/// </summary>
internal sealed class AbpMvcStaticRegistration : IDisposable
{
    private const int AuthorizeFilterOrder = -1;
    private const int AuditFilterOrder = -3;
    private const int ValidationFilterOrder = -2;
    private const int UnitOfWorkFilterOrder = -1;
    private const int ExceptionFilterOrder = -1;
    private const int GlobalFeatureFilterOrder = -2;
    private const int AntiForgeryFilterOrder = 0;
    private const int FeatureFilterOrder = 1;
    private const int ErrorPageFilterOrder = 0;

    private static readonly object SyncRoot = new object();

    internal const string AbpUiRouteName = "AbpUi";
    private const string AbpUiRouteUrl = "Abp/{action}";
    internal const string AbpLanguagesRouteName = "AbpLanguages";
    private const string AbpLanguagesRouteUrl = "Abp/Languages/{action}";
    internal const string AbpCultureRouteName = "AbpCulture";
    private const string AbpCultureRouteUrl = "{culture}/{controller}/{action}/{id}";

    private readonly IControllerFactory _controllerFactory;
    private readonly IControllerFactory _previousControllerFactory;
    private readonly object[] _filters;
    private readonly RouteBase? _abpUiRoute;
    private readonly RouteBase? _abpLanguagesRoute;
    private readonly RouteBase? _cultureRoute;
    private readonly IModelBinderProvider? _modelBinderProvider;
    private bool _disposed;

    private AbpMvcStaticRegistration(
        IControllerFactory controllerFactory,
        IControllerFactory previousControllerFactory,
        object[] filters,
        RouteBase? abpUiRoute,
        RouteBase? abpLanguagesRoute,
        RouteBase? cultureRoute,
        IModelBinderProvider? modelBinderProvider)
    {
        _controllerFactory = controllerFactory;
        _previousControllerFactory = previousControllerFactory;
        _filters = filters;
        _abpUiRoute = abpUiRoute;
        _abpLanguagesRoute = abpLanguagesRoute;
        _cultureRoute = cultureRoute;
        _modelBinderProvider = modelBinderProvider;
    }

    public static AbpMvcStaticRegistration Register(IServiceProvider serviceProvider)
    {
        Check.NotNull(serviceProvider, nameof(serviceProvider));

        lock (SyncRoot)
        {
            var controllerFactory = serviceProvider.GetRequiredService<AbpMvcControllerFactory>();
            var authorizeFilter = serviceProvider.GetRequiredService<AbpMvcAuthorizeFilter>();
            var globalFeatureFilter = serviceProvider.GetRequiredService<AbpMvcGlobalFeatureFilter>();
            var featureFilter = serviceProvider.GetRequiredService<AbpMvcFeatureFilter>();
            var auditFilter = serviceProvider.GetRequiredService<AbpMvcAuditFilter>();
            var validationFilter = serviceProvider.GetRequiredService<AbpMvcValidationFilter>();
            var uowFilter = serviceProvider.GetRequiredService<AbpMvcUowFilter>();
            var exceptionFilter = serviceProvider.GetRequiredService<AbpMvcExceptionFilter>();
            var errorPageFilter = serviceProvider.GetRequiredService<AbpMvcErrorPageFilter>();
            var antiForgeryFilter = serviceProvider.GetRequiredService<AbpMvcAntiForgeryFilter>();

            var previousControllerFactory = ControllerBuilder.Current.GetControllerFactory();
            ControllerBuilder.Current.SetControllerFactory(controllerFactory);

            AddFilter(globalFeatureFilter, GlobalFeatureFilterOrder);
            AddFilter(authorizeFilter, AuthorizeFilterOrder);
            AddFilter(featureFilter, FeatureFilterOrder);
            AddFilter(auditFilter, AuditFilterOrder);
            AddFilter(validationFilter, ValidationFilterOrder);
            AddFilter(uowFilter, UnitOfWorkFilterOrder);
            AddFilter(antiForgeryFilter, AntiForgeryFilterOrder);
            AddFilter(errorPageFilter, ErrorPageFilterOrder);
            AddFilter(exceptionFilter, ExceptionFilterOrder);

            var cultureRoute = AddCultureRoute(serviceProvider);
            var abpLanguagesRoute = AddAbpLanguagesRoute();
            var abpUiRoute = AddAbpUiRoute();

            IModelBinderProvider? extraPropertiesBinderProvider = null;
            if (!ModelBinderProviders.BinderProviders.OfType<AbpExtraPropertiesDictionaryModelBinderProvider>().Any())
            {
                extraPropertiesBinderProvider = new AbpExtraPropertiesDictionaryModelBinderProvider();
                ModelBinderProviders.BinderProviders.Insert(0, extraPropertiesBinderProvider);
            }

            return new AbpMvcStaticRegistration(
                controllerFactory,
                previousControllerFactory,
                new object[]
                {
                    authorizeFilter,
                    globalFeatureFilter,
                    featureFilter,
                    auditFilter,
                    validationFilter,
                    uowFilter,
                    exceptionFilter,
                    errorPageFilter,
                    antiForgeryFilter
                },
                abpUiRoute,
                abpLanguagesRoute,
                cultureRoute,
                extraPropertiesBinderProvider
            );
        }
    }

    private static RouteBase? AddCultureRoute(IServiceProvider serviceProvider)
    {
        var aspNetLocalizationOptions = serviceProvider
            .GetRequiredService<IOptions<AbpAspNetLocalizationOptions>>()
            .Value;
        var requestLocalizationOptions = serviceProvider
            .GetRequiredService<IOptions<AbpRequestLocalizationOptions>>()
            .Value;
        if (!aspNetLocalizationOptions.UseRouteBasedCulture &&
            !requestLocalizationOptions.UseRouteBasedCulture)
        {
            return null;
        }

        if (RouteTable.Routes.OfType<Route>().Any(route =>
            string.Equals(route.Url, AbpCultureRouteUrl, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var constraint = new AbpCultureRouteConstraint(
            serviceProvider.GetRequiredService<IOptions<AbpLocalizationOptions>>()
        );
        var route = new Route(
            AbpCultureRouteUrl,
            new RouteValueDictionary(new
            {
                controller = "Home",
                action = "Index",
                id = UrlParameter.Optional
            }),
            new RouteValueDictionary(new { culture = constraint }),
            new RouteValueDictionary(),
            new MvcRouteHandler()
        );

        RouteTable.Routes.Insert(0, route);
        return route;
    }

    private static RouteBase? AddAbpLanguagesRoute()
    {
        if (RouteTable.Routes.OfType<Route>().Any(route =>
            string.Equals(route.Url, AbpLanguagesRouteUrl, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var route = new Route(
            AbpLanguagesRouteUrl,
            new RouteValueDictionary(new
            {
                controller = "AbpLanguages",
                action = "Switch"
            }),
            new RouteValueDictionary(new
            {
                action = "Switch"
            }),
            new RouteValueDictionary(),
            new MvcRouteHandler()
        );

        RouteTable.Routes.Insert(0, route);
        return route;
    }

    private static void AddFilter(object filter, int order)
    {
        if (!GlobalFilters.Filters.Contains(filter))
        {
            GlobalFilters.Filters.Add(filter, order);
        }
    }

    private static RouteBase? AddAbpUiRoute()
    {
        if (RouteTable.Routes.OfType<Route>().Any(route =>
            string.Equals(route.Url, AbpUiRouteUrl, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var route = new Route(
            AbpUiRouteUrl,
            new RouteValueDictionary(new
            {
                controller = "AbpUi",
                action = "ApplicationConfigurationScript"
            }),
            new RouteValueDictionary(new
            {
                action = "ApplicationConfigurationScript|ApplicationLocalizationScript|ServiceProxyScript"
            }),
            new RouteValueDictionary(),
            new MvcRouteHandler()
        );

        RouteTable.Routes.Insert(0, route);
        return route;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        lock (SyncRoot)
        {
            if (ReferenceEquals(ControllerBuilder.Current.GetControllerFactory(), _controllerFactory))
            {
                ControllerBuilder.Current.SetControllerFactory(_previousControllerFactory);
            }

            foreach (var filter in _filters)
            {
                if (GlobalFilters.Filters.Contains(filter))
                {
                    GlobalFilters.Filters.Remove(filter);
                }
            }

            if (_abpUiRoute != null && RouteTable.Routes.Contains(_abpUiRoute))
            {
                RouteTable.Routes.Remove(_abpUiRoute);
            }

            if (_abpLanguagesRoute != null && RouteTable.Routes.Contains(_abpLanguagesRoute))
            {
                RouteTable.Routes.Remove(_abpLanguagesRoute);
            }

            if (_cultureRoute != null && RouteTable.Routes.Contains(_cultureRoute))
            {
                RouteTable.Routes.Remove(_cultureRoute);
            }

            if (_modelBinderProvider != null &&
                ModelBinderProviders.BinderProviders.Contains(_modelBinderProvider))
            {
                ModelBinderProviders.BinderProviders.Remove(_modelBinderProvider);
            }
        }
    }

    internal static void ResetForTests()
    {
        lock (SyncRoot)
        {
            ControllerBuilder.Current.SetControllerFactory(new DefaultControllerFactory());

            var abpFilters = GlobalFilters.Filters
                .Where(filter =>
                    filter.Instance is AbpMvcAuthorizeFilter ||
                    filter.Instance is AbpMvcFeatureFilter ||
                    filter.Instance is AbpMvcGlobalFeatureFilter ||
                    filter.Instance is AbpMvcAuditFilter ||
                    filter.Instance is AbpMvcValidationFilter ||
                    filter.Instance is AbpMvcUowFilter ||
                    filter.Instance is AbpMvcExceptionFilter ||
                    filter.Instance is AbpMvcErrorPageFilter ||
                    filter.Instance is AbpMvcAntiForgeryFilter)
                .Select(filter => filter.Instance)
                .ToArray();

            foreach (var filter in abpFilters)
            {
                GlobalFilters.Filters.Remove(filter);
            }

            var abpRoutes = RouteTable.Routes
                .OfType<Route>()
                .Where(route =>
                    string.Equals(route.Url, AbpUiRouteUrl, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(route.Url, AbpLanguagesRouteUrl, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(route.Url, AbpCultureRouteUrl, StringComparison.OrdinalIgnoreCase)
                )
                .ToArray();

            foreach (var route in abpRoutes)
            {
                RouteTable.Routes.Remove(route);
            }

            var extraProviders = ModelBinderProviders.BinderProviders
                .OfType<AbpExtraPropertiesDictionaryModelBinderProvider>()
                .ToArray();
            foreach (var provider in extraProviders)
            {
                ModelBinderProviders.BinderProviders.Remove(provider);
            }
        }
    }
}
