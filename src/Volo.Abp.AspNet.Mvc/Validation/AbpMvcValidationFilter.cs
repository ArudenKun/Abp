using System;
using System.Linq;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Data;
using Volo.Abp.Threading;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Validation;

/// <summary>
/// Validates MVC model state and, for controllers implementing <see cref="IValidationEnabled"/>,
/// action arguments using ABP's method invocation validator for JSON/API requests.
/// Mirrors modern ABP's <c>AbpValidationActionFilter</c>, which skips actions returning
/// non-object (view/form) results so MVC controllers can render ModelState errors themselves.
/// </summary>
public class AbpMvcValidationFilter : IActionFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcValidationFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    public virtual void OnActionExecuting(ActionExecutingContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        AbpMvcActionHelper.SetActionDescriptor(filterContext.HttpContext, filterContext.ActionDescriptor);

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!options.EnableValidation)
        {
            return;
        }

        var methodInfo = filterContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return;
        }

        var controller = filterContext.Controller as Controller;
        if (controller == null)
        {
            return;
        }

        if (AbpMvcActionHelper.IsValidationDisabled(controller, filterContext.ActionDescriptor, methodInfo))
        {
            return;
        }

        foreach (var parameterValue in filterContext.ActionParameters.Values)
        {
            if (parameterValue is IHasExtraProperties extensible)
            {
                BindExtraPropertiesFromRequest(filterContext.HttpContext, extensible, controller.ModelState);
                AbpExtraPropertiesHelper.NormalizeAndConvert(
                    extensible,
                    extensible.GetType(),
                    (key, message) => controller.ModelState.AddModelError(key, message)
                );
            }
        }

        // HTML/form actions (for example Account/Login) handle invalid ModelState by
        // returning the same view with validation messages. Only throw an ABP validation
        // exception when the caller expects JSON, so the exception can be converted to a
        // structured 400 response by AbpMvcExceptionFilter.
        if (!AbpMvcActionHelper.ShouldReturnJson(filterContext.HttpContext, methodInfo))
        {
            return;
        }

        var modelStateValidator = services.GetRequiredService<IAbpMvcModelStateValidator>();
        modelStateValidator.Validate(controller.ModelState);

        if (controller is not IValidationEnabled)
        {
            return;
        }

        var effectiveMethod = AbpMvcActionHelper.GetEffectiveMethodInfo(
            controller.GetType(),
            methodInfo
        ) ?? methodInfo;

        var parameterValues = effectiveMethod.GetParameters()
            .Select(parameter =>
                parameter.Name != null &&
                filterContext.ActionParameters.TryGetValue(parameter.Name, out var value)
                    ? value
                    : null
            )
            .ToArray();

        var validator = services.GetRequiredService<IMethodInvocationValidator>();
        AsyncHelper.RunSync(() => validator.ValidateAsync(
            new MethodInvocationValidationContext(controller, effectiveMethod, parameterValues)
        ));
    }

    public virtual void OnActionExecuted(ActionExecutedContext filterContext)
    {
    }

    protected virtual void BindExtraPropertiesFromRequest(
        System.Web.HttpContextBase httpContext,
        IHasExtraProperties target,
        ModelStateDictionary modelState)
    {
        if (httpContext?.Request == null)
        {
            return;
        }

        var values = new System.Collections.Generic.Dictionary<string, (string Key, string? Value)>(
            StringComparer.OrdinalIgnoreCase
        );

        var query = httpContext.Request.QueryString;
        if (query != null)
        {
            foreach (var key in query.AllKeys)
            {
                AddRequestValue(values, key, query[key]);
            }
        }

        try
        {
            var form = httpContext.Request.Form;
            if (form != null)
            {
                foreach (var key in form.AllKeys)
                {
                    AddRequestValue(values, key, form[key]);
                }
            }
        }
        catch
        {
            // Some test hosts and non-form requests do not expose a form collection.
        }

        if (values.Count == 0)
        {
            return;
        }

        var extensionInfo = Volo.Abp.ObjectExtending.ObjectExtensionManager.Instance.GetOrNull(target.GetType());
        foreach (var item in values)
        {
            var key = item.Value.Key;
            var rawValue = item.Value.Value;
            var propertyInfo = extensionInfo?.GetPropertyOrNull(item.Key);
            try
            {
                object? converted;
                if (propertyInfo == null)
                {
                    converted = rawValue;
                }
                else if (string.IsNullOrWhiteSpace(rawValue))
                {
                    converted = propertyInfo.Type == typeof(string)
                        ? rawValue
                        : propertyInfo.Type.IsValueType && Nullable.GetUnderlyingType(propertyInfo.Type) == null
                            ? Activator.CreateInstance(propertyInfo.Type)
                            : null;
                }
                else
                {
                    converted = AbpExtraPropertiesHelper.ConvertToType(rawValue, propertyInfo.Type);
                }

                target.ExtraProperties[item.Key] = converted;
            }
            catch (Exception ex)
            {
                modelState.AddModelError(
                    $"ExtraProperties[{item.Key}]",
                    $"The value of '{item.Key}' is not valid: {ex.Message}"
                );
            }
        }
    }

    private static void AddRequestValue(
        System.Collections.Generic.Dictionary<string, (string Key, string? Value)> values,
        string? key,
        string? value)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        var index = key!.IndexOf("ExtraProperties[", StringComparison.Ordinal);
        if (index < 0)
        {
            return;
        }

        var start = index + "ExtraProperties[".Length;
        var end = key.IndexOf(']', start);
        if (end <= start)
        {
            return;
        }

        var propertyName = key.Substring(start, end - start);
        values[propertyName] = (key, value);
    }
}
