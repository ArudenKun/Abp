using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using Volo.Abp.Application.Services;

namespace Volo.Abp.AspNet.WebApi.Conventional;

/// <summary>
/// Maps conventional <see cref="IApplicationService"/> / <see cref="IRemoteService"/> types
/// to dynamic Web API controller/action metadata.
/// </summary>
public class ConventionalApiControllerRegistry
{
    private readonly Dictionary<string, ConventionalControllerEntry> _entries =
        new(StringComparer.OrdinalIgnoreCase);

    public ConventionalApiControllerRegistry(AbpConventionalControllerOptions options)
    {
        Check.NotNull(options, nameof(options));

        foreach (var setting in options.ConventionalControllerSettings)
        {
            RegisterAssembly(setting);
        }
    }

    public bool TryGetEntry(string rootPath, string controllerName, out ConventionalControllerEntry entry)
    {
        return _entries.TryGetValue(BuildKey(rootPath, controllerName), out entry!);
    }

    public IReadOnlyCollection<ConventionalControllerEntry> GetAllEntries() => _entries.Values;

    private void RegisterAssembly(ConventionalControllerSetting setting)
    {
        var types = setting.Assembly
            .GetTypes()
            .Where(t =>
                t.IsPublic &&
                !t.IsAbstract &&
                !t.IsGenericTypeDefinition &&
                (typeof(IApplicationService).IsAssignableFrom(t) || typeof(IRemoteService).IsAssignableFrom(t)) &&
                (setting.TypePredicate == null || setting.TypePredicate(t))
            );

        foreach (var type in types)
        {
            var typeRemoteService = type.GetCustomAttributes(true).OfType<RemoteServiceAttribute>().FirstOrDefault();
            if (typeRemoteService != null && !typeRemoteService.IsEnabled)
            {
                continue;
            }

            var controllerName = !string.IsNullOrWhiteSpace(typeRemoteService?.Name)
                ? typeRemoteService!.Name!.Trim('/')
                : NormalizeControllerName(type.Name);
            var key = BuildKey(setting.RootPath, controllerName);
            _entries[key] = new ConventionalControllerEntry(setting.RootPath, controllerName, type, setting);
        }
    }

    private static string BuildKey(string rootPath, string controllerName)
    {
        return $"{rootPath.Trim('/')}/{controllerName}";
    }

    public static string NormalizeControllerName(string typeName)
    {
        var suffixes = new[] { "ApplicationService", "AppService", "Service" };
        foreach (var suffix in suffixes)
        {
            if (typeName.Length > suffix.Length &&
                typeName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return typeName.Substring(0, typeName.Length - suffix.Length);
            }
        }

        return typeName;
    }

    public static string NormalizeActionName(string methodName)
    {
        return methodName.EndsWith("Async", StringComparison.OrdinalIgnoreCase) &&
               methodName.Length > "Async".Length
            ? methodName.Substring(0, methodName.Length - "Async".Length)
            : methodName;
    }

    public static HttpMethod InferHttpMethod(MethodInfo method)
    {
        var attributeVerb = GetAttributeHttpMethod(method);
        if (attributeVerb != null)
        {
            return attributeVerb;
        }

        var name = method.Name;
        if (name.StartsWith("Get", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Find", StringComparison.OrdinalIgnoreCase))
        {
            return HttpMethod.Get;
        }

        if (name.StartsWith("Update", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Put", StringComparison.OrdinalIgnoreCase))
        {
            return HttpMethod.Put;
        }

        if (name.StartsWith("Delete", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Remove", StringComparison.OrdinalIgnoreCase))
        {
            return HttpMethod.Delete;
        }

        if (name.StartsWith("Patch", StringComparison.OrdinalIgnoreCase))
        {
            return new HttpMethod("PATCH");
        }

        if (name.StartsWith("Create", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Insert", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Post", StringComparison.OrdinalIgnoreCase))
        {
            return HttpMethod.Post;
        }

        return HttpMethod.Post;
    }

    private static HttpMethod? GetAttributeHttpMethod(MethodInfo method)
    {
        foreach (var attribute in method.GetCustomAttributes(true))
        {
            var attributeName = attribute.GetType().Name;
            if (string.Equals(attributeName, "HttpGetAttribute", StringComparison.OrdinalIgnoreCase))
            {
                return HttpMethod.Get;
            }
            if (string.Equals(attributeName, "HttpPostAttribute", StringComparison.OrdinalIgnoreCase))
            {
                return HttpMethod.Post;
            }
            if (string.Equals(attributeName, "HttpPutAttribute", StringComparison.OrdinalIgnoreCase))
            {
                return HttpMethod.Put;
            }
            if (string.Equals(attributeName, "HttpDeleteAttribute", StringComparison.OrdinalIgnoreCase))
            {
                return HttpMethod.Delete;
            }
            if (string.Equals(attributeName, "HttpPatchAttribute", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpMethod("PATCH");
            }
        }

        return null;
    }

    public static bool IsSimpleType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            type = underlying;
        }

        return type.IsPrimitive ||
               type.IsEnum ||
               type == typeof(string) ||
               type == typeof(decimal) ||
               type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) ||
               type == typeof(TimeSpan) ||
               type == typeof(Guid) ||
               type == typeof(Uri);
    }
}

public enum ConventionalApiBindingSource
{
    Path,
    Query,
    Body
}

public sealed class ConventionalApiParameterMetadata
{
    public string Name { get; }

    public string NameOnMethod { get; }

    public Type ParameterType { get; }

    public ConventionalApiBindingSource BindingSource { get; }

    public bool IsOptional { get; }

    public ConventionalApiParameterMetadata(
        string name,
        string nameOnMethod,
        Type parameterType,
        ConventionalApiBindingSource bindingSource,
        bool isOptional = true)
    {
        Name = name;
        NameOnMethod = nameOnMethod;
        ParameterType = parameterType;
        BindingSource = bindingSource;
        IsOptional = isOptional;
    }
}

public sealed class ConventionalApiActionMetadata
{
    public MethodInfo Method { get; }

    public string ActionName { get; }

    public string NormalizedActionName { get; }

    public HttpMethod HttpMethod { get; }

    public string RouteTemplate { get; }

    public string? RouteName { get; }

    public IReadOnlyList<ConventionalApiParameterMetadata> Parameters { get; }

    public bool IsProxyScriptingEnabled { get; }

    public ConventionalApiActionMetadata(
        MethodInfo method,
        string actionName,
        HttpMethod httpMethod,
        string routeTemplate,
        IReadOnlyList<ConventionalApiParameterMetadata> parameters,
        bool isProxyScriptingEnabled,
        string? routeName = null)
    {
        Method = method;
        ActionName = actionName;
        NormalizedActionName = ConventionalApiControllerRegistry.NormalizeActionName(actionName);
        HttpMethod = httpMethod;
        RouteTemplate = routeTemplate;
        RouteName = routeName;
        Parameters = parameters;
        IsProxyScriptingEnabled = isProxyScriptingEnabled;
    }
}

public sealed class ConventionalControllerEntry
{
    public string RootPath { get; }

    public string ControllerName { get; }

    public Type ServiceType { get; }

    public ConventionalControllerSetting Setting { get; }

    public string ProxyNamespace { get; }

    public bool IsProxyScriptingEnabled { get; }

    public IReadOnlyList<ConventionalApiActionMetadata> Actions { get; }

    public ConventionalControllerEntry(
        string rootPath,
        string controllerName,
        Type serviceType,
        ConventionalControllerSetting setting)
    {
        RootPath = rootPath.Trim('/');
        ControllerName = controllerName;
        ServiceType = serviceType;
        Setting = setting;

        var typeRemoteService = serviceType.GetCustomAttributes(true)
            .OfType<RemoteServiceAttribute>()
            .FirstOrDefault();

        IsProxyScriptingEnabled = setting.EnableProxyScripting &&
            typeRemoteService?.IsMetadataEnabled != false;

        ProxyNamespace = BuildProxyNamespace(setting.ProxyNamespaceFormat, RootPath, ControllerName);
        Actions = BuildActions(serviceType, RootPath, ControllerName, IsProxyScriptingEnabled);
    }

    private static string BuildProxyNamespace(string? format, string rootPath, string controllerName)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            format = "abp.services.{rootPath}.{controllerName}";
        }

        return format!
            .Replace("{rootPath}", rootPath.Replace("/", "."))
            .Replace("{controllerName}", controllerName)
            .Replace("{controller}", controllerName)
            .Trim('.');
    }

    private static IReadOnlyList<ConventionalApiActionMetadata> BuildActions(
        Type serviceType,
        string rootPath,
        string controllerName,
        bool controllerProxyEnabled)
    {
        var methods = serviceType
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && !m.IsGenericMethodDefinition)
            .ToArray();

        var actions = new List<ConventionalApiActionMetadata>();

        foreach (var method in methods)
        {
            var methodRemoteService = method.GetCustomAttributes(true)
                .OfType<RemoteServiceAttribute>()
                .FirstOrDefault();

            if (methodRemoteService != null && !methodRemoteService.IsEnabled)
            {
                continue;
            }

            var actionName = !string.IsNullOrWhiteSpace(methodRemoteService?.Name)
                ? methodRemoteService!.Name!
                : method.Name;

            var httpMethod = ConventionalApiControllerRegistry.InferHttpMethod(method);
            var isBodyVerb = httpMethod == HttpMethod.Post || httpMethod == HttpMethod.Put ||
                             string.Equals(httpMethod.Method, "PATCH", StringComparison.OrdinalIgnoreCase);

            var parameters = new List<ConventionalApiParameterMetadata>();
            var hasPathId = false;

            foreach (var parameter in method.GetParameters())
            {
                var parameterType = parameter.ParameterType;
                var isSimple = ConventionalApiControllerRegistry.IsSimpleType(parameterType);

                if (string.Equals(parameter.Name, "id", StringComparison.OrdinalIgnoreCase) && isSimple)
                {
                    hasPathId = true;
                    parameters.Add(new ConventionalApiParameterMetadata(
                        parameter.Name!,
                        parameter.Name!,
                        parameterType,
                        ConventionalApiBindingSource.Path,
                        parameter.IsOptional
                    ));
                    continue;
                }

                if (isSimple)
                {
                    parameters.Add(new ConventionalApiParameterMetadata(
                        parameter.Name!,
                        parameter.Name!,
                        parameterType,
                        ConventionalApiBindingSource.Query,
                        parameter.IsOptional
                    ));
                    continue;
                }

                if (isBodyVerb)
                {
                    parameters.Add(new ConventionalApiParameterMetadata(
                        parameter.Name!,
                        parameter.Name!,
                        parameterType,
                        ConventionalApiBindingSource.Body,
                        parameter.IsOptional
                    ));
                    continue;
                }

                var properties = parameterType
                    .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Where(property =>
                        property.CanRead &&
                        property.GetIndexParameters().Length == 0 &&
                        (property.CanWrite || !property.GetMethod!.IsPrivate))
                    .ToArray();

                if (properties.Length == 0)
                {
                    parameters.Add(new ConventionalApiParameterMetadata(
                        parameter.Name!,
                        parameter.Name!,
                        parameterType,
                        ConventionalApiBindingSource.Query,
                        parameter.IsOptional
                    ));
                }
                else
                {
                    foreach (var property in properties)
                    {
                        parameters.Add(new ConventionalApiParameterMetadata(
                            property.Name,
                            parameter.Name!,
                            property.PropertyType,
                            ConventionalApiBindingSource.Query,
                            true
                        ));
                    }
                }
            }

            var normalizedActionName = ConventionalApiControllerRegistry.NormalizeActionName(actionName);
            var routeName = IsConventionalAction(normalizedActionName, httpMethod, hasPathId)
                ? null
                : BuildAuxiliaryRouteName(normalizedActionName);
            var routeUrl = $"api/{rootPath}/{controllerName}";
            if (!string.IsNullOrEmpty(routeName))
            {
                routeUrl += "/" + routeName;
            }
            if (hasPathId)
            {
                routeUrl += "/{id}";
            }

            var proxyEnabled = controllerProxyEnabled &&
                methodRemoteService?.IsMetadataEnabled != false;

            actions.Add(new ConventionalApiActionMetadata(
                method,
                actionName,
                httpMethod,
                routeUrl,
                parameters,
                proxyEnabled,
                routeName
            ));
        }

        return actions;
    }

    private static bool IsConventionalAction(
        string normalizedActionName,
        HttpMethod httpMethod,
        bool hasPathId)
    {
        var method = httpMethod.Method;

        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            return hasPathId
                ? IsOneOf(normalizedActionName, "Get", "Find")
                : IsOneOf(normalizedActionName, "GetList", "GetAll", "GetListByInput");
        }

        if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            return IsOneOf(normalizedActionName, "Create", "Insert", "Post");
        }

        if (string.Equals(method, "PUT", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "PATCH", StringComparison.OrdinalIgnoreCase))
        {
            return IsOneOf(normalizedActionName, "Update", "Put", "Patch");
        }

        if (string.Equals(method, "DELETE", StringComparison.OrdinalIgnoreCase))
        {
            return IsOneOf(normalizedActionName, "Delete", "Remove");
        }

        return false;
    }

    private static bool IsOneOf(string value, params string[] expectedValues)
    {
        return expectedValues.Any(expected =>
            string.Equals(value, expected, StringComparison.OrdinalIgnoreCase)
        );
    }

    public static string BuildAuxiliaryRouteName(string normalizedActionName)
    {
        var actionName = normalizedActionName;

        if (actionName.Length > "GetList".Length &&
            actionName.StartsWith("GetList", StringComparison.OrdinalIgnoreCase))
        {
            actionName = actionName.Substring("GetList".Length);
        }
        else if (actionName.Length > "Get".Length &&
                 actionName.StartsWith("Get", StringComparison.OrdinalIgnoreCase))
        {
            actionName = actionName.Substring("Get".Length);
        }

        return ToKebabCase(actionName);
    }

    private static string ToKebabCase(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var current = value[i];
            if (current == '_' || current == ' ')
            {
                if (builder.Length > 0 && builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }
                continue;
            }

            var isUpper = char.IsUpper(current);
            var previousIsLowerOrDigit = i > 0 &&
                (char.IsLower(value[i - 1]) || char.IsDigit(value[i - 1]));
            var nextIsLower = i + 1 < value.Length && char.IsLower(value[i + 1]);
            var previousIsUpper = i > 0 && char.IsUpper(value[i - 1]);

            if (isUpper &&
                builder.Length > 0 &&
                builder[builder.Length - 1] != '-' &&
                (previousIsLowerOrDigit || (previousIsUpper && nextIsLower)))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(current));
        }

        return builder.ToString().Trim('-');
    }
}
