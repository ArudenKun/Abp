using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.WebApi.Conventional;
using Volo.Abp.AspNet.WebApi.Controllers;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.WebApi.Validation;

/// <summary>
/// Validates Web API 2 model state and action arguments using <see cref="IObjectValidator"/>.
/// </summary>
public class AbpApiValidationFilter : IActionFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiValidationFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual async Task<HttpResponseMessage> ExecuteActionFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();

        if (options.EnableValidation &&
            !AbpWebApiActionHelper.IsValidationDisabled(actionContext.ActionDescriptor, methodInfo))
        {
            var modelStateValidator = services.GetRequiredService<IAbpApiModelStateValidator>();
            modelStateValidator.Validate(actionContext.ModelState);

            if (methodInfo != null)
            {
                var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
                var effectiveMethod = controllerType != null
                    ? AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo
                    : methodInfo;

                var validationTarget = GetValidationTarget(actionContext);

                if (validationTarget is IValidationEnabled || validationTarget is AbpApiController)
                {
                    var methodInvocationValidator = services.GetService<IMethodInvocationValidator>();
                    if (methodInvocationValidator != null)
                    {
                        var parameterValues = effectiveMethod.GetParameters()
                            .Select(parameter =>
                                parameter.Name != null &&
                                actionContext.ActionArguments.TryGetValue(parameter.Name, out var value)
                                    ? value
                                    : null
                            )
                            .ToArray();

                        await methodInvocationValidator.ValidateAsync(
                            new MethodInvocationValidationContext(
                                validationTarget,
                                effectiveMethod,
                                parameterValues
                            )
                        );
                    }
                }
                else
                {
                    var objectValidator = services.GetService<IObjectValidator>();
                    if (objectValidator != null)
                    {
                        foreach (var argument in actionContext.ActionArguments.Values)
                        {
                            if (argument != null)
                            {
                                await objectValidator.ValidateAsync(argument);
                            }
                        }
                    }
                }
            }
        }

        return await continuation();
    }

    protected virtual object GetValidationTarget(HttpActionContext actionContext)
    {
        var controller = actionContext.ControllerContext?.Controller;
        if (controller is ConventionalApiControllerHost conventionalHost)
        {
            return conventionalHost.ServiceInstance;
        }

        return controller!;
    }
}
