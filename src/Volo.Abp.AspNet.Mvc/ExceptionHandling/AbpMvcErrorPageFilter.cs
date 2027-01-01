using System.Net;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Replaces HTML 404 status results (for example <c>HttpNotFound()</c>) with the configured
/// not-found view while preserving the HTTP 404 status code. JSON/AJAX requests are unchanged.
/// </summary>
public class AbpMvcErrorPageFilter : IResultFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcErrorPageFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    public virtual void OnResultExecuting(ResultExecutingContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        if (filterContext.IsChildAction || filterContext.Result == null)
        {
            return;
        }

        var statusCodeResult = filterContext.Result as HttpStatusCodeResult;
        if (statusCodeResult == null)
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!options.EnableExceptionHandling || !options.EnableHtmlErrorPages)
        {
            return;
        }

        var statusCode = statusCodeResult.StatusCode;
        var errorPageOptions = services.GetRequiredService<IOptions<AbpErrorPageOptions>>().Value;
        var isMapped = errorPageOptions.GetErrorViewUrl(statusCode) != null;
        if (statusCode != (int)HttpStatusCode.NotFound && !isMapped)
        {
            return;
        }

        var actionDescriptor = AbpMvcActionHelper.GetActionDescriptor(filterContext);
        var methodInfo = actionDescriptor?.GetMethodInfoOrNull();
        if (AbpMvcActionHelper.ShouldReturnJson(filterContext.HttpContext, methodInfo) ||
            !AbpMvcActionHelper.IsHtmlErrorPageRequest(filterContext.HttpContext))
        {
            return;
        }

        var response = filterContext.HttpContext.Response;
        response.StatusCode = statusCode;
        response.TrySkipIisCustomErrors = true;
        response.SuppressFormsAuthenticationRedirect = true;

        var resultFactory = services.GetRequiredService<AbpMvcErrorPageResultFactory>();
        filterContext.Result = resultFactory.CreateErrorViewResult(statusCode);
    }

    public virtual void OnResultExecuted(ResultExecutedContext filterContext)
    {
    }
}
