using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.WebApi.Conventional;
using Volo.Abp.Http;
using Volo.Abp.Http.Modeling;
using Volo.Abp.Http.ProxyScripting.Generators;
using Volo.Abp.Reflection;

namespace Volo.Abp.AspNet.WebApi.ProxyScripting;

/// <summary>
/// Builds an <see cref="ApplicationApiDescriptionModel"/> for conventional Web API services and
/// applies registered <see cref="IPropertyApiDescriptionModelContributor"/> implementations
/// (for example FluentValidation metadata).
/// </summary>
public class AbpWebApiApiDescriptionModelProvider : IApiDescriptionModelProvider
{
    protected AbpAspNetWebApiOptions Options { get; }
    protected IPropertyApiDescriptionModelContributor[] PropertyContributors { get; }

    public AbpWebApiApiDescriptionModelProvider(
        IOptions<AbpAspNetWebApiOptions> options,
        IEnumerable<IPropertyApiDescriptionModelContributor> propertyContributors)
    {
        Options = Check.NotNull(options, nameof(options)).Value;
        PropertyContributors = propertyContributors?.ToArray()
            ?? Array.Empty<IPropertyApiDescriptionModelContributor>();
    }

    public virtual Task<ApplicationApiDescriptionModel> CreateApiModelAsync(
        ApplicationApiDescriptionModelRequestDto input)
    {
        input ??= new ApplicationApiDescriptionModelRequestDto();
        return CreateApiModelAsync(input, serviceName: null);
    }

    public virtual async Task<ApplicationApiDescriptionModel> CreateApiModelAsync(
        ApplicationApiDescriptionModelRequestDto input,
        string? serviceName)
    {
        input ??= new ApplicationApiDescriptionModelRequestDto();

        var registry = new ConventionalApiControllerRegistry(Options.ConventionalControllers);
        var model = ApplicationApiDescriptionModel.Create();
        var entries = FilterEntries(registry, serviceName);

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

                controller.Type = entry.ProxyNamespace;
                controller.ControllerName = entry.ControllerName;
                controller.IsRemoteService = true;

                var actionIndex = 0;
                foreach (var actionMetadata in entry.Actions.Where(action => action.IsProxyScriptingEnabled))
                {
                    var action = CreateActionDescription(entry, actionMetadata);
                    var key = $"{actionMetadata.ActionName}_{actionIndex++}";
                    controller.Actions[key] = action;

                    if (input.IncludeTypes)
                    {
                        await AddCustomTypesAsync(model, actionMetadata.Method, input.IncludeDescriptions);
                    }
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

        model.NormalizeOrder();
        return model;
    }

    protected virtual List<ConventionalControllerEntry> FilterEntries(
        ConventionalApiControllerRegistry registry,
        string? serviceName)
    {
        var entries = registry
            .GetAllEntries()
            .Where(entry => entry.IsProxyScriptingEnabled)
            .ToList();

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return entries;
        }

        var normalized = serviceName!.Trim().Trim('/').Replace('.', '/');
        return entries
            .Where(entry =>
                string.Equals(
                    $"{entry.RootPath}/{entry.ControllerName}",
                    normalized,
                    StringComparison.OrdinalIgnoreCase
                ) ||
                string.Equals(entry.ControllerName, normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    entry.ProxyNamespace,
                    serviceName.Trim().Trim('/'),
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .ToList();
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
        action.ReturnValue = ReturnValueApiDescriptionModel.Create(
            returnType,
            new List<string>()
        );

        return action;
    }

    protected virtual async Task AddCustomTypesAsync(
        ApplicationApiDescriptionModel applicationModel,
        MethodInfo method,
        bool includeDescriptions)
    {
        foreach (var parameter in method.GetParameters())
        {
            await AddCustomTypesAsync(applicationModel, parameter.ParameterType, includeDescriptions);
        }

        await AddCustomTypesAsync(
            applicationModel,
            UnwrapTaskReturnType(method.ReturnType),
            includeDescriptions
        );
    }

    protected virtual async Task AddCustomTypesAsync(
        ApplicationApiDescriptionModel applicationModel,
        Type? type,
        bool includeDescriptions)
    {
        if (type == null || type.IsGenericParameter)
        {
            return;
        }

        type = UnwrapTaskReturnType(type);

        if (type == typeof(object) ||
            type == typeof(void) ||
            type == typeof(Enum) ||
            type == typeof(ValueType) ||
            TypeHelper.IsPrimitiveExtended(type))
        {
            return;
        }

        if (TypeHelper.IsDictionary(type, out var keyType, out var valueType))
        {
            await AddCustomTypesAsync(applicationModel, keyType, includeDescriptions);
            await AddCustomTypesAsync(applicationModel, valueType, includeDescriptions);
            return;
        }

        if (TypeHelper.IsEnumerable(type, out var itemType))
        {
            await AddCustomTypesAsync(applicationModel, itemType, includeDescriptions);
            return;
        }

        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            await AddCustomTypesAsync(
                applicationModel,
                type.GetGenericTypeDefinition(),
                includeDescriptions
            );

            foreach (var genericArgument in type.GetGenericArguments())
            {
                await AddCustomTypesAsync(applicationModel, genericArgument, includeDescriptions);
            }

            return;
        }

        var typeName = CalculateTypeName(type);
        if (applicationModel.Types.ContainsKey(typeName))
        {
            return;
        }

        var typeModel = TypeApiDescriptionModel.Create(type);
        applicationModel.Types[typeName] = typeModel;

        await ContributeToPropertiesAsync(typeModel, type);

        await AddCustomTypesAsync(applicationModel, type.BaseType, includeDescriptions);

        foreach (
            var property in type
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.DeclaringType == type)
        )
        {
            await AddCustomTypesAsync(applicationModel, property.PropertyType, includeDescriptions);
        }
    }

    protected virtual async Task ContributeToPropertiesAsync(TypeApiDescriptionModel typeModel, Type type)
    {
        if (PropertyContributors.Length == 0 || typeModel.Properties == null || typeModel.Properties.Length == 0)
        {
            return;
        }

        var propertyInfos = type
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.DeclaringType == type)
            .ToDictionary(p => p.Name, p => p);

        foreach (var propertyModel in typeModel.Properties)
        {
            if (!propertyInfos.TryGetValue(propertyModel.Name, out var propertyInfo))
            {
                continue;
            }

            var context = new PropertyApiDescriptionModelContributionContext(
                propertyModel,
                propertyInfo,
                type
            );

            foreach (var contributor in PropertyContributors)
            {
                await contributor.ContributeAsync(context);
            }
        }
    }

    protected static string CalculateTypeName(Type type)
    {
        if (!type.IsGenericTypeDefinition)
        {
            return TypeHelper.GetFullNameHandlingNullableAndGenerics(type);
        }

        var index = 0;
        var argumentList = string.Join(
            ",",
            type.GetGenericArguments().Select(_ => "T" + index++)
        );

        return $"{type.FullName!.Substring(0, type.FullName!.IndexOf('`'))}<{argumentList}>";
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
        return TypeHelper.GetFullNameHandlingNullableAndGenerics(type);
    }

    private static string GetTypeSimpleName(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        return (underlying ?? type).Name;
    }
}
