using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.Auditing;

namespace Volo.Abp.AspNet.WebApi.Auditing;

/// <summary>
/// Records Web API 2 action execution details into ABP's ambient <see cref="IAuditLogScope"/>.
/// </summary>
public class AbpApiAuditFilter : IActionFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiAuditFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual async Task<System.Net.Http.HttpResponseMessage> ExecuteActionFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<System.Net.Http.HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        var auditingOptions = services.GetRequiredService<IOptions<AbpAuditingOptions>>().Value;

        if (!options.EnableAuditing || !auditingOptions.IsEnabled)
        {
            return await continuation();
        }

        var auditingManager = services.GetService<IAuditingManager>();
        var auditLogScope = auditingManager?.Current;
        if (auditLogScope == null)
        {
            return await continuation();
        }

        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return await continuation();
        }

        var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = controllerType != null
            ? AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo
            : methodInfo;

        var auditingHelper = services.GetService<IAuditingHelper>();
        if (auditingHelper != null &&
            !auditingHelper.ShouldSaveAudit(effectiveMethod, defaultValue: true))
        {
            return await continuation();
        }

        AuditLogActionInfo? actionInfo = null;
        if (!auditingOptions.DisableLogActionInfo && auditingHelper != null)
        {
            var auditedType = effectiveMethod.GetBaseDefinition().DeclaringType
                              ?? effectiveMethod.DeclaringType
                              ?? controllerType;

            actionInfo = auditingHelper.CreateAuditLogAction(
                auditLogScope.Log,
                auditedType ?? controllerType!,
                effectiveMethod,
                new Dictionary<string, object?>(actionContext.ActionArguments)
            );
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            return await continuation();
        }
        catch (Exception ex)
        {
            if (!auditLogScope.Log.Exceptions.Contains(ex))
            {
                auditLogScope.Log.Exceptions.Add(ex);
            }

            throw;
        }
        finally
        {
            stopwatch.Stop();
            if (actionInfo != null)
            {
                actionInfo.ExecutionDuration = (int)stopwatch.ElapsedMilliseconds;
                auditLogScope.Log.Actions.Add(actionInfo);
            }
        }
    }
}
