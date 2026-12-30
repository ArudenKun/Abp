using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.ProxyScripting;
using Volo.Abp.AspNet.WebApi.Conventional;
using Volo.Abp.Http.Modeling;
using Volo.Abp.Http.ProxyScripting.Generators;
using Volo.Abp.Http.ProxyScripting.Generators.JQuery;

namespace Volo.Abp.AspNet.WebApi.ProxyScripting;

/// <summary>
/// Generates dynamic jQuery client proxies for conventional/dynamic Web API application services.
/// Uses ABP's modern <see cref="JQueryProxyScriptGenerator"/> over an API description model
/// built from <see cref="ConventionalApiControllerRegistry"/>.
/// </summary>
public class AbpWebApiClientProxyScriptProvider : IAbpClientProxyScriptProvider
{
    private readonly ConventionalApiControllerRegistry _registry;
    private readonly JQueryProxyScriptGenerator _generator;
    private readonly ConcurrentDictionary<string, string> _cache =
        new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public AbpWebApiClientProxyScriptProvider(IOptions<AbpAspNetWebApiOptions> options)
    {
        Check.NotNull(options, nameof(options));

        _registry = new ConventionalApiControllerRegistry(options.Value.ConventionalControllers);
        _generator = new JQueryProxyScriptGenerator(
            Microsoft.Extensions.Options.Options.Create(new DynamicJavaScriptProxyOptions())
        );
    }

    public virtual Task<string> GetScriptAsync(string? serviceName = null)
    {
        return Task.FromResult(GetScript(serviceName));
    }

    public virtual string GetScript(string? serviceName = null)
    {
        var cacheKey = string.IsNullOrWhiteSpace(serviceName)
            ? "__all__"
            : serviceName!.Trim().Trim('/');

        return _cache.GetOrAdd(cacheKey, _ => BuildScript(serviceName));
    }

    protected virtual string BuildScript(string? serviceName)
    {
        var model = ApplicationApiDescriptionModel.Create();
        var entries = FilterEntries(serviceName);

        foreach (var group in entries.GroupBy(entry => entry.RootPath, StringComparer.OrdinalIgnoreCase))
        {
            var rootPath = group.Key;
            var module = ModuleApiDescriptionModel.Create(rootPath, "Default");
            module.RootPath = rootPath;

            foreach (var entry in group)
            {
                if (!entry.IsProxyScriptingEnabled)
                {
                    continue;
                }

                var controller = ControllerApiDescriptionModel.Create(
                    entry.ControllerName,
                    rootPath,
                    true,
                    false,
                    "1.0",
                    entry.ServiceType,
                    new HashSet<Type>()
                );

                // JQueryProxyScriptGenerator derives the JS namespace from ControllerApiDescriptionModel.Type.
                controller.Type = entry.ProxyNamespace;
                controller.ControllerName = entry.ControllerName;
                controller.IsRemoteService = true;

                var actionIndex = 0;
                foreach (var actionMetadata in entry.Actions.Where(action => action.IsProxyScriptingEnabled))
                {
                    var action = CreateActionDescription(entry, actionMetadata);
                    var key = $"{actionMetadata.ActionName}_{actionIndex++}";
                    controller.Actions[key] = action;
                }

                if (controller.Actions.Count > 0)
                {
                    module.Controllers[entry.ControllerName] = controller;
                }
            }

            if (module.Controllers.Count > 0)
            {
                model.Modules[rootPath] = module;
            }
        }

        return _generator.CreateScript(model);
    }

    protected virtual List<ConventionalControllerEntry> FilterEntries(string? serviceName)
    {
        var entries = _registry
            .GetAllEntries()
            .Where(entry => entry.IsProxyScriptingEnabled)
            .ToList();

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return entries;
        }

        var normalized = serviceName!.Trim().Trim('/').Replace('.', '/');
        var filtered = entries
            .Where(entry =>
                string.Equals($"{entry.RootPath}/{entry.ControllerName}", normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.ControllerName, normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.ProxyNamespace, serviceName.Trim().Trim('/'), StringComparison.OrdinalIgnoreCase)
            )
            .ToList();

        return filtered;
    }

    protected virtual ActionApiDescriptionModel CreateActionDescription(
        ConventionalControllerEntry entry,
        ConventionalApiActionMetadata metadata)
    {
        var action = ActionApiDescriptionModel.Create(
            uniqueName: $"{entry.ControllerName}.{metadata.ActionName}",
            method: metadata.Method,
            url: metadata.RouteTemplate,
            httpMethod: metadata.HttpMethod.Method,
            supportedVersions: new List<string> { "1.0" }
        );

        action.Name = metadata.ActionName;
        action.Parameters.Clear();

        foreach (var parameter in metadata.Parameters)
        {
            action.Parameters.Add(new ParameterApiDescriptionModel
            {
                NameOnMethod = parameter.NameOnMethod,
                Name = parameter.Name,
                JsonName = parameter.Name,
                Type = GetTypeName(parameter.ParameterType),
                TypeSimple = GetTypeSimpleName(parameter.ParameterType),
                IsOptional = parameter.IsOptional,
                DefaultValue = null,
                ConstraintTypes = Array.Empty<string>(),
                BindingSourceId = GetBindingSourceId(parameter.BindingSource)
            });
        }

        var returnType = UnwrapTaskReturnType(metadata.Method.ReturnType);
        action.ReturnValue = ReturnValueApiDescriptionModel.Create(returnType, new List<string>());

        return action;
    }

    private static string GetBindingSourceId(ConventionalApiBindingSource bindingSource)
    {
        switch (bindingSource)
        {
            case ConventionalApiBindingSource.Path:
                return ParameterBindingSources.Path;
            case ConventionalApiBindingSource.Body:
                return ParameterBindingSources.Body;
            default:
                return ParameterBindingSources.Query;
        }
    }

    private static Type UnwrapTaskReturnType(Type returnType)
    {
        if (returnType == typeof(Task))
        {
            return typeof(void);
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            return returnType.GetGenericArguments()[0];
        }

        return returnType;
    }

    private static string GetTypeName(Type type)
    {
        return type.FullName ?? type.Name;
    }

    private static string GetTypeSimpleName(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        return (underlying ?? type).Name;
    }
}
