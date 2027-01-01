using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Web;
using System.Web.Mvc;
using System.Web.Mvc.Async;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Mvc.Controllers;

/// <summary>
/// Resolves MVC controllers from the request scoped service provider established by the OWIN
/// request scope middleware. Falls back to the root service provider and finally to MVC's default
/// controller activation when no service registration exists.
/// </summary>
public class AbpMvcControllerFactory : DefaultControllerFactory
{
    private const string ControllerSuffix = "Controller";
    private const string NamespacesTokenKey = "Namespaces";
    private const string UseNamespaceFallbackTokenKey = "UseNamespaceFallback";

    private static readonly Lazy<IReadOnlyList<Type>> ControllerTypes = new Lazy<IReadOnlyList<Type>>(FindControllerTypes);

    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;
    private readonly ConditionalWeakTable<IController, object> _ownedControllers =
        new ConditionalWeakTable<IController, object>();

    public AbpMvcControllerFactory(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    /// <summary>
    /// Finds controller types in loaded assemblies without relying on ASP.NET's <c>BuildManager</c>,
    /// which is not available outside a hosted ASP.NET application (for example in unit tests).
    /// When hosted, MVC's own lookup remains the fallback so attribute routing and assembly-level
    /// discovery keep working exactly as in standard MVC.
    /// </summary>
    protected override Type GetControllerType(RequestContext requestContext, string controllerName)
    {
        var controllerType = FindControllerTypeFromLoadedAssemblies(requestContext, controllerName);
        if (controllerType != null)
        {
            return controllerType;
        }

        if (HttpRuntime.AppDomainAppId != null)
        {
            return base.GetControllerType(requestContext, controllerName);
        }

        return null!;
    }

    private static Type FindControllerTypeFromLoadedAssemblies(RequestContext requestContext, string controllerName)
    {
        if (string.IsNullOrEmpty(controllerName))
        {
            return null!;
        }

        var candidates = ControllerTypes.Value
            .Where(type => string.Equals(
                type.Name.Substring(0, type.Name.Length - ControllerSuffix.Length),
                controllerName,
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (candidates.Count == 0)
        {
            return null!;
        }

        var routeData = requestContext?.RouteData;
        var routeNamespaces = GetRouteNamespaces(routeData);
        var useNamespaceFallback = routeData == null ||
            !routeData.DataTokens.TryGetValue(UseNamespaceFallbackTokenKey, out var fallbackValue) ||
            !Equals(fallbackValue, false);

        if (routeNamespaces != null)
        {
            var routeMatches = candidates
                .Where(type => routeNamespaces.Any(ns => IsNamespaceMatch(ns, type.Namespace)))
                .ToList();

            if (routeMatches.Count > 0 || !useNamespaceFallback)
            {
                return routeMatches.Count > 0 ? routeMatches[0] : null!;
            }
        }

        var defaultNamespaces = ControllerBuilder.Current.DefaultNamespaces;
        if (defaultNamespaces.Count > 0)
        {
            var defaultMatches = candidates
                .Where(type => defaultNamespaces.Any(ns => IsNamespaceMatch(ns, type.Namespace)))
                .ToList();

            if (defaultMatches.Count > 0)
            {
                return defaultMatches[0];
            }
        }

        return candidates[0];
    }

    private static IReadOnlyList<string>? GetRouteNamespaces(RouteData? routeData)
    {
        if (routeData == null || !routeData.DataTokens.TryGetValue(NamespacesTokenKey, out var value))
        {
            return null;
        }

        if (value is not IEnumerable<string> namespaces)
        {
            return null;
        }

        var namespaceList = namespaces.ToList();
        return namespaceList.Count > 0 ? namespaceList : null;
    }

    private static bool IsNamespaceMatch(string? requestedNamespace, string? targetNamespace)
    {
        if (requestedNamespace == null)
        {
            return false;
        }

        targetNamespace ??= string.Empty;

        if (requestedNamespace.Length == 0)
        {
            return true;
        }

        if (!requestedNamespace.EndsWith(".*", StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(requestedNamespace, targetNamespace, StringComparison.OrdinalIgnoreCase);
        }

        requestedNamespace = requestedNamespace.Substring(0, requestedNamespace.Length - 2);

        return targetNamespace.StartsWith(requestedNamespace, StringComparison.OrdinalIgnoreCase) &&
               (requestedNamespace.Length == targetNamespace.Length ||
                targetNamespace[requestedNamespace.Length] == '.');
    }

    private static IReadOnlyList<Type> FindControllerTypes()
    {
        var controllerTypes = new List<Type>();

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(type => type != null).ToArray()!;
            }
            catch
            {
                continue;
            }

            foreach (var type in types)
            {
                if (type != null &&
                    type.IsPublic &&
                    !type.IsAbstract &&
                    type.Name.EndsWith(ControllerSuffix, StringComparison.OrdinalIgnoreCase) &&
                    typeof(IController).IsAssignableFrom(type))
                {
                    controllerTypes.Add(type);
                }
            }
        }

        return controllerTypes;
    }

    protected override IController? GetControllerInstance(RequestContext? requestContext, Type? controllerType)
    {
        if (controllerType == null)
        {
            var notFoundController = TryCreateNotFoundController(requestContext);
            if (notFoundController != null)
            {
                return notFoundController;
            }

            return base.GetControllerInstance(requestContext, controllerType);
        }

        var serviceProvider = _serviceProviderAccessor.GetServiceProvider(requestContext?.HttpContext);

        var controller = serviceProvider.GetService(controllerType) as IController;
        if (controller == null)
        {
            // Not registered in the DI container; preserve MVC's default activation behavior.
            controller = base.GetControllerInstance(requestContext, controllerType);
            if (controller != null)
            {
                TrackAsOwned(controller);
            }
        }
        else if (ReferenceEquals(serviceProvider, _serviceProviderAccessor.RootServiceProvider))
        {
            // Resolved from the root provider, so the factory is responsible for disposal.
            TrackAsOwned(controller);
        }

        if (controller is AbpController abpController && abpController.LazyServiceProvider == null)
        {
            abpController.LazyServiceProvider = new AbpLazyServiceProvider(serviceProvider);
        }

        // Use the synchronous pipeline for synchronous actions so ambient values set by
        // action filters (for example the ambient unit of work) flow into the action.
        // Controllers that configure a custom action invoker are left untouched.
        if (controller is Controller mvcController &&
            mvcController.ActionInvoker.GetType() == typeof(AsyncControllerActionInvoker))
        {
            mvcController.ActionInvoker = new AbpMvcActionInvoker();
        }

        return controller;
    }

    private IController? TryCreateNotFoundController(RequestContext? requestContext)
    {
        var httpContext = requestContext?.HttpContext;
        if (httpContext == null)
        {
            return null;
        }

        var serviceProvider = _serviceProviderAccessor.GetServiceProvider(httpContext);
        var options = serviceProvider.GetService<IOptions<AbpAspNetMvcOptions>>()?.Value;
        if (options == null ||
            !options.EnableExceptionHandling ||
            !options.EnableHtmlErrorPages ||
            httpContext.Response?.HeadersWritten == true ||
            !AbpMvcActionHelper.IsHtmlErrorPageRequest(httpContext))
        {
            return null;
        }

        var resultFactory = serviceProvider.GetService<AbpMvcErrorPageResultFactory>();
        if (resultFactory == null)
        {
            return null;
        }

        var controllerName = requestContext!.RouteData?.Values["controller"] as string;
        var actionName = requestContext.RouteData?.Values["action"] as string;
        var logger = serviceProvider.GetService<ILogger<AbpMvcControllerFactory>>()
                     ?? NullLogger<AbpMvcControllerFactory>.Instance;

        logger.LogWarning(
            "No MVC controller was found for path '{RequestPath}' (controller '{ControllerName}', action '{ActionName}'). Rendering the HTML 404 page.",
            httpContext.Request?.Path,
            controllerName,
            actionName
        );

        var notFoundController = new AbpMvcNotFoundController(resultFactory);
        TrackAsOwned(notFoundController);
        return notFoundController;
    }

    public override void ReleaseController(IController controller)
    {
        if (controller == null)
        {
            return;
        }

        if (_ownedControllers.TryGetValue(controller, out _))
        {
            _ownedControllers.Remove(controller);
            base.ReleaseController(controller);
        }

        // Controllers resolved from a request scope are disposed by that scope.
    }

    private void TrackAsOwned(IController controller)
    {
        _ownedControllers.GetValue(controller, _ => new object());
    }
}
