using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Threading;

namespace Abp.AspNet.SampleApp;

public static class PermissionHelper
{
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
