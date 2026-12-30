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

        var candidates = actions
            .Where(action => action.HttpMethod == requestMethod)
            .ToList();

        if (candidates.Count == 0)
        {
            throw new HttpResponseException(System.Net.HttpStatusCode.MethodNotAllowed);
        }

        // Prefer Get(id) when an id route value is present, or GetList() when absent.
        var match = candidates
            .OrderByDescending(action => hasId
                ? action.Parameters.Any(p => p.BindingSource == ConventionalApiBindingSource.Path)
                : action.Parameters.All(p => p.BindingSource != ConventionalApiBindingSource.Path))
            .First();

        return new ConventionalHttpActionDescriptor(conventionalDescriptor, match);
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
