using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;

namespace Volo.Abp.AspNet.Mvc.UI.Theming;

public static class AbpThemingHtmlHelperExtensions
{
    public static string GetThemeLayout(this HtmlHelper htmlHelper, string layoutName)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(layoutName, nameof(layoutName));

        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        var themeManager = services?.GetService<IThemeManager>();
        if (themeManager == null)
        {
            throw new AbpException(
                "The current request service provider does not contain IThemeManager. " +
                "UI theme layouts can only be resolved during an ABP web request."
            );
        }

        return themeManager.CurrentTheme.GetLayoutPath(layoutName);
    }

    public static ITheme GetCurrentTheme(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        var themeManager = services?.GetService<IThemeManager>();
        if (themeManager == null)
        {
            throw new AbpException(
                "The current request service provider does not contain IThemeManager."
            );
        }

        return themeManager.CurrentTheme;
    }
}
