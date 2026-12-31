using System.Web;
using Abp.AspNet.SampleApp.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Volo.Abp.AspNet.Owin;

namespace Abp.AspNet.SampleApp;

public static class SampleAppLocalizer
{
    public static string L(string key, params object[] args)
    {
        try
        {
            var services = HttpContext.Current?.GetOwinContext().GetAbpRequestServices();
            var factory = services?.GetService<IStringLocalizerFactory>();
            var localizer = factory?.Create(typeof(SampleAppResource));
            if (localizer != null)
            {
                return localizer[key, args].Value;
            }
        }
        catch
        {
            // Fall back to the key when localization services are not available (for example design time).
        }

        return key;
    }
}
