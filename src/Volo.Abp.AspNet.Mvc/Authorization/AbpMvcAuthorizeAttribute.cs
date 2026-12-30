using System;
using System.Net;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.Authorization;

/// <summary>
/// Legacy style permission authorization attribute for ASP.NET MVC 5 controllers.
/// Permissions are checked by <see cref="AbpMvcAuthorizeFilter"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public class AbpMvcAuthorizeAttribute : AuthorizeAttribute
{
    /// <summary>
    /// Permission names required to execute the action.
    /// </summary>
    public string[] Permissions { get; set; }

    /// <summary>
    /// When true, all permissions must be granted. When false (default), at least one permission
    /// must be granted (legacy ABP behavior).
    /// </summary>
    public bool RequireAllPermissions { get; set; }

    public AbpMvcAuthorizeAttribute(params string[] permissions)
    {
        Permissions = permissions ?? Array.Empty<string>();
    }

    /// <summary>
    /// Permission checks are performed centrally by <see cref="AbpMvcAuthorizeFilter"/>.
    /// This attribute only carries metadata; it must not run MVC's default authentication-only
    /// <see cref="AuthorizeAttribute"/> logic as a separate filter.
    /// </summary>
    public override void OnAuthorization(AuthorizationContext filterContext)
    {
    }

    protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        var httpContext = filterContext.HttpContext;
        if (!httpContext.Request.IsAjaxRequest())
        {
            base.HandleUnauthorizedRequest(filterContext);
            return;
        }

        var isAuthenticated = httpContext.User?.Identity?.IsAuthenticated ?? false;
        httpContext.Response.StatusCode = isAuthenticated
            ? (int)HttpStatusCode.Forbidden
            : (int)HttpStatusCode.Unauthorized;
        httpContext.Response.SuppressFormsAuthenticationRedirect = true;

        filterContext.Result = new HttpStatusCodeResult(httpContext.Response.StatusCode);
    }
}
