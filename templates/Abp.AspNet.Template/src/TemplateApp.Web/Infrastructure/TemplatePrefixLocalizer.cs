using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using TemplateApp.Localization;
using Volo.Abp.AspNet.Owin;

namespace TemplateApp;

public static class TemplatePrefixLocalizer
{
    public static string L(string key, params object[] args)
    {
        try
        {
            var services = HttpContext.Current?.GetOwinContext().GetAbpRequestServices();
            var factory = services?.GetService<IStringLocalizerFactory>();
            var localizer = factory?.Create(typeof(TemplatePrefixResource));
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
