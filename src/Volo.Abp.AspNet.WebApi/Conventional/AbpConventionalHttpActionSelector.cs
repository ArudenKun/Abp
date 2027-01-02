using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Controllers;

namespace Volo.Abp.AspNet.WebApi.Conventional;

/// <summary>
/// Selects actions on <see cref="ConventionalHttpControllerDescriptor"/> based on HTTP verb and parameters,
/// or by action name for legacy dynamic service routes.
/// Delegates to the default <see cref="IHttpActionSelector"/> for standard <see cref="ApiController"/>s.
/// </summary>
public class AbpConventionalHttpActionSelector : IHttpActionSelector
{
    private readonly IHttpActionSelector _innerSelector;

    public AbpConventionalHttpActionSelector(IHttpActionSelector innerSelector)
    {
        _innerSelector = Check.NotNull(innerSelector, nameof(innerSelector));
    }

    public HttpActionDescriptor SelectAction(HttpControllerContext controllerContext)
    {
        if (controllerContext.ControllerDescriptor is not ConventionalHttpControllerDescriptor conventionalDescriptor)
        {
            return _innerSelector.SelectAction(controllerContext);
        }

        var requestMethod = controllerContext.Request.Method;
        var actions = conventionalDescriptor.Entry.Actions;

        if (controllerContext.RouteData.Values.TryGetValue("action", out var actionValue) &&
            actionValue is string requestedAction &&
            !string.IsNullOrWhiteSpace(requestedAction))
        {
            var namedRouteAction = actions
                .Where(action =>
                    action.HttpMethod == requestMethod &&
                    !string.IsNullOrEmpty(action.RouteName) &&
                    string.Equals(action.RouteName, requestedAction, StringComparison.OrdinalIgnoreCase))
                .OrderBy(action => action.Parameters.Count)
                .FirstOrDefault();

            if (namedRouteAction != null)
            {
                return new ConventionalHttpActionDescriptor(conventionalDescriptor, namedRouteAction);
            }

            var normalizedRequestedAction = ConventionalApiControllerRegistry.NormalizeActionName(requestedAction);
            var legacyCandidates = actions
                .Where(action =>
                    action.HttpMethod == requestMethod &&
                    (string.Equals(action.NormalizedActionName, normalizedRequestedAction, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(action.ActionName, requestedAction, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(action => action.Parameters.Count)
                .ToList();

            if (legacyCandidates.Count == 0)
            {
                throw new HttpResponseException(System.Net.HttpStatusCode.MethodNotAllowed);
            }

            return new ConventionalHttpActionDescriptor(conventionalDescriptor, legacyCandidates[0]);
        }

        var hasId = controllerContext.RouteData.Values.TryGetValue("id", out var idValue) &&
                    idValue != null &&
                    idValue != RouteParameter.Optional;

        if (hasId && idValue is string idSegment && !string.IsNullOrWhiteSpace(idSegment))
        {
            var namedRouteAction = actions
                .Where(action =>
                    action.HttpMethod == requestMethod &&
                    !string.IsNullOrEmpty(action.RouteName) &&
                    string.Equals(action.RouteName, idSegment, StringComparison.OrdinalIgnoreCase))
                .OrderBy(action => action.Parameters.Count)
                .FirstOrDefault();

            if (namedRouteAction != null)
            {
                return new ConventionalHttpActionDescriptor(conventionalDescriptor, namedRouteAction);
            }
        }

        var candidates = actions
            .Where(action => action.HttpMethod == requestMethod)
            .ToList();

        if (candidates.Count == 0)
        {
            throw new HttpResponseException(System.Net.HttpStatusCode.MethodNotAllowed);
        }

        var queryKeys = new HashSet<string>(
            controllerContext.Request.GetQueryNameValuePairs().Select(pair => pair.Key),
            StringComparer.OrdinalIgnoreCase
        );

        // Prefer the action whose route/query parameters best match the request.
        // This keeps REST routes such as GET /api/app/IdentityUser?filter=... and
        // GET /api/app/IdentityUser?userName=... unambiguous when a service has
        // multiple GET actions.
        var match = candidates
            .OrderByDescending(action => GetQueryMatchScore(action, queryKeys))
            .ThenByDescending(action => hasId
                ? action.Parameters.Any(p => p.BindingSource == ConventionalApiBindingSource.Path)
                : action.Parameters.All(p => p.BindingSource != ConventionalApiBindingSource.Path))
            .ThenBy(action => GetConventionalActionNameScore(
                action,
                requestMethod,
                hasId
            ))
            .ThenBy(action => action.Parameters.Count)
            .First();

        return new ConventionalHttpActionDescriptor(conventionalDescriptor, match);
    }

    private static int GetConventionalActionNameScore(
        ConventionalApiActionMetadata action,
        HttpMethod requestMethod,
        bool hasId)
    {
        var name = action.NormalizedActionName;
        var method = requestMethod.Method;

        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            if (hasId)
            {
                return NameIsOneOf(name, "Get", "Find") ? 0 : 1;
            }

            return NameIsOneOf(name, "GetList", "GetAll", "GetListByInput") ? 0 : 1;
        }

        if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            return NameIsOneOf(name, "Create", "Insert", "Post") ? 0 : 1;
        }

        if (string.Equals(method, "PUT", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "PATCH", StringComparison.OrdinalIgnoreCase))
        {
            return NameIsOneOf(name, "Update", "Put", "Patch") ? 0 : 1;
        }

        if (string.Equals(method, "DELETE", StringComparison.OrdinalIgnoreCase))
        {
            return NameIsOneOf(name, "Delete", "Remove") ? 0 : 1;
        }

        return 1;
    }

    private static bool NameIsOneOf(string name, params string[] expectedNames)
    {
        return expectedNames.Any(expected =>
            string.Equals(name, expected, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static int GetQueryMatchScore(
        ConventionalApiActionMetadata action,
        HashSet<string> queryKeys
    )
    {
        var score = 0;

        foreach (var parameter in action.Parameters)
        {
            if (parameter.BindingSource == ConventionalApiBindingSource.Path)
            {
                continue;
            }

            if (queryKeys.Contains(parameter.Name))
            {
                score += 2;
                continue;
            }

            var properties = parameter.ParameterType.GetProperties(BindingFlags.Instance | BindingFlags.Public);
            if (properties.Any(property => property.CanRead && queryKeys.Contains(property.Name)))
            {
                score += 1;
            }
        }

        return score;
    }

    public ILookup<string, HttpActionDescriptor> GetActionMapping(HttpControllerDescriptor controllerDescriptor)
    {
        if (controllerDescriptor is not ConventionalHttpControllerDescriptor conventionalDescriptor)
        {
            return _innerSelector.GetActionMapping(controllerDescriptor);
        }

        return conventionalDescriptor.Entry.Actions
            .Select(action => (HttpActionDescriptor)new ConventionalHttpActionDescriptor(
                conventionalDescriptor,
                action
            ))
            .ToLookup(descriptor => descriptor.ActionName, StringComparer.OrdinalIgnoreCase);
    }
}

public sealed class ConventionalHttpActionDescriptor : ReflectedHttpActionDescriptor
{
    private readonly Collection<HttpMethod> _supportedHttpMethods;

    public ConventionalApiActionMetadata Metadata { get; }

    public ConventionalHttpActionDescriptor(
        HttpControllerDescriptor controllerDescriptor,
        ConventionalApiActionMetadata metadata)
        : base(controllerDescriptor, metadata.Method)
    {
        Metadata = Check.NotNull(metadata, nameof(metadata));
        _supportedHttpMethods = new Collection<HttpMethod> { metadata.HttpMethod };
    }

    public override Collection<HttpMethod> SupportedHttpMethods => _supportedHttpMethods;

    public override Collection<HttpParameterDescriptor> GetParameters()
    {
        var parameters = base.GetParameters();

        // Complex types on query-style verbs are bound from the URI (for example
        // GetListAsync(GetListInput input) on GET /api/app/book). POST/PUT/PATCH keep
        // Web API's default body binding for complex types.
        var isBodyVerb = _supportedHttpMethods.Any(method =>
            method == HttpMethod.Post || method == HttpMethod.Put ||
            string.Equals(method.Method, "PATCH", StringComparison.OrdinalIgnoreCase)
        );

        if (!isBodyVerb)
        {
            return new Collection<HttpParameterDescriptor>(
                parameters
                    .Select(parameter => (HttpParameterDescriptor)new ConventionalFromUriParameterDescriptor(
                        this,
                        parameter
                    ))
                    .ToList()
            );
        }

        return parameters;
    }

    public override async Task<object> ExecuteAsync(
        HttpControllerContext controllerContext,
        IDictionary<string, object> arguments,
        CancellationToken cancellationToken)
    {
        var host = controllerContext.Controller as ConventionalApiControllerHost
                   ?? throw new AbpException("Expected ConventionalApiControllerHost.");

        var parameters = MethodInfo.GetParameters();
        var args = new object?[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            if (arguments != null && arguments.TryGetValue(param.Name, out var val))
            {
                args[i] = val;
            }
            else if (param.HasDefaultValue)
            {
                args[i] = param.DefaultValue;
            }
        }

        var result = MethodInfo.Invoke(host.ServiceInstance, args);
        if (result is Task task)
        {
            await task.ConfigureAwait(false);
            var taskType = task.GetType();
            if (taskType.IsGenericType)
            {
                return taskType.GetProperty("Result")!.GetValue(task)!;
            }

            return null!;
        }

        return result!;
    }
}

/// <summary>
/// Wraps a reflected parameter descriptor and adds <see cref="FromUriAttribute"/> so query-style
/// conventional actions bind complex parameters from the request URI.
/// </summary>
public sealed class ConventionalFromUriParameterDescriptor : ReflectedHttpParameterDescriptor
{
    public ConventionalFromUriParameterDescriptor(
        HttpActionDescriptor actionDescriptor,
        HttpParameterDescriptor parameter)
        : base(actionDescriptor, GetParameterInfo(parameter))
    {
    }

    private static System.Reflection.ParameterInfo GetParameterInfo(HttpParameterDescriptor parameter)
    {
        if (parameter is ReflectedHttpParameterDescriptor reflected)
        {
            return reflected.ParameterInfo;
        }

        throw new AbpException(
            $"Cannot bind conventional action parameter '{parameter.ParameterName}': " +
            $"parameter descriptor '{parameter.GetType().FullName}' is not reflected."
        );
    }

    public override Collection<TAttribute> GetCustomAttributes<TAttribute>()
    {
        var attributes = new Collection<TAttribute>(
            new List<TAttribute>(base.GetCustomAttributes<TAttribute>())
        );

        if (typeof(TAttribute) == typeof(FromUriAttribute) ||
            typeof(ParameterBindingAttribute).IsAssignableFrom(typeof(TAttribute)))
        {
            var fromUri = new FromUriAttribute();
            if (fromUri is TAttribute typed && !attributes.Contains(typed))
            {
                attributes.Add(typed);
            }
        }

        return attributes;
    }
}
