using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.Authorization;

/// <summary>
/// HtmlHelper extensions for checking ABP permissions from Razor views.
/// </summary>
public static class AbpHtmlHelperAuthorizationExtensions
{
    /// <summary>
    /// Returns true when the current authenticated user is granted the specified permission.
    /// </summary>
    public static bool IsGranted(this HtmlHelper htmlHelper, string permissionName)
    {
        var httpContext = HttpContext.Current;
        if (httpContext == null || httpContext.User?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var owinContext = httpContext.GetOwinContext();
        var services = owinContext.GetAbpRequestServices();
        var permissionChecker = services.GetRequiredService<IPermissionChecker>();

        return AsyncHelper.RunSync(() => permissionChecker.IsGrantedAsync(permissionName));
    }
}
