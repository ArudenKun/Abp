using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Auditing;
using Volo.Abp.AspNet.Mvc.Extensions;

namespace Volo.Abp.AspNet.Mvc.Auditing;

/// <summary>
/// Records MVC action executions into the current auditing scope created by the OWIN auditing middleware.
/// Mirrors modern ABP's <c>AbpAuditActionFilter</c>.
/// </summary>
public class AbpMvcAuditFilter : IActionFilter
{
    private const string AuditDataStackKey = "__AbpAuditFilterData";

    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcAuditFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    public virtual void OnActionExecuting(ActionExecutingContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        AbpMvcActionHelper.SetActionDescriptor(filterContext.HttpContext, filterContext.ActionDescriptor);

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var mvcOptions = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!mvcOptions.EnableAuditing)
        {
            return;
        }

        if (filterContext.IsChildAction && !mvcOptions.EnableAuditingForChildActions)
        {
            return;
        }

        var methodInfo = filterContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return;
        }

        var auditingOptions = services.GetRequiredService<IOptions<AbpAuditingOptions>>().Value;
        if (!auditingOptions.IsEnabled)
        {
            return;
        }

        var auditLogScope = services.GetService<IAuditingManager>()?.Current;
        if (auditLogScope == null)
        {
            // No auditing scope is available (for example the OWIN auditing middleware is disabled).
            // Modern ABP's audit action filter also skips logging in this case.
            return;
        }

        var effectiveMethod = AbpMvcActionHelper.GetEffectiveMethodInfo(
            filterContext.ActionDescriptor.ControllerDescriptor.ControllerType,
            methodInfo
        ) ?? methodInfo;

        var auditingHelper = services.GetRequiredService<IAuditingHelper>();
        if (!auditingHelper.ShouldSaveAudit(effectiveMethod, defaultValue: true))
        {
            return;
        }

        AuditLogActionInfo? actionInfo = null;
        if (!auditingOptions.DisableLogActionInfo)
        {
            // Use the declaring controller type rather than a dynamic proxy type
            // (controllers resolved through DI/interception are Castle proxies).
            var auditedType = effectiveMethod.GetBaseDefinition().DeclaringType
                              ?? effectiveMethod.DeclaringType
                              ?? filterContext.ActionDescriptor.ControllerDescriptor.ControllerType;

            actionInfo = auditingHelper.CreateAuditLogAction(
                auditLogScope.Log,
                auditedType,
                effectiveMethod,
                filterContext.ActionParameters
            );
        }

        GetStack(filterContext.HttpContext).Push(
            new AbpMvcAuditFilterData(Stopwatch.StartNew(), auditLogScope.Log, actionInfo)
        );
    }

    public virtual void OnActionExecuted(ActionExecutedContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        var auditData = Pop(filterContext.HttpContext);
        if (auditData == null)
        {
            return;
        }

        auditData.Stopwatch.Stop();

        if (auditData.ActionInfo != null)
        {
            auditData.ActionInfo.ExecutionDuration =
                Convert.ToInt32(auditData.Stopwatch.Elapsed.TotalMilliseconds);
            auditData.AuditLog.Actions.Add(auditData.ActionInfo);
        }

        if (filterContext.Exception != null &&
            !auditData.AuditLog.Exceptions.Contains(filterContext.Exception))
        {
            auditData.AuditLog.Exceptions.Add(filterContext.Exception);
        }
    }

    protected static Stack<AbpMvcAuditFilterData> GetStack(HttpContextBase httpContext)
    {
        if (httpContext.Items[AuditDataStackKey] is Stack<AbpMvcAuditFilterData> stack)
        {
            return stack;
        }

        stack = new Stack<AbpMvcAuditFilterData>();
        httpContext.Items[AuditDataStackKey] = stack;
        return stack;
    }

    protected static AbpMvcAuditFilterData? Pop(HttpContextBase httpContext)
    {
        if (httpContext.Items[AuditDataStackKey] is not Stack<AbpMvcAuditFilterData> stack ||
            stack.Count == 0)
        {
            return null;
        }

        return stack.Pop();
    }
}
