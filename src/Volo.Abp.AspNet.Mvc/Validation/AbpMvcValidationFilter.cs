using System;
using System.Linq;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Threading;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Validation;

/// <summary>
/// Validates MVC model state and, for controllers implementing <see cref="IValidationEnabled"/>,
/// action arguments using ABP's method invocation validator.
/// Mirrors modern ABP's <c>AbpValidationActionFilter</c>.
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
}
