using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.AspNet.Localization;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Resolves the request culture and applies it to the current thread for the rest of the request.
/// </summary>
public class AbpOwinRequestLocalizationMiddleware
{
    private readonly IAbpRequestCultureResolver _cultureResolver;
    private readonly AbpAspNetOwinOptions _owinOptions;
    private readonly AbpAspNetLocalizationOptions _localizationOptions;

    public AbpOwinRequestLocalizationMiddleware(
        IAbpRequestCultureResolver cultureResolver,
        IOptions<AbpAspNetOwinOptions> owinOptions,
        IOptions<AbpAspNetLocalizationOptions> localizationOptions)
    {
        _cultureResolver = cultureResolver;
        _owinOptions = owinOptions.Value;
        _localizationOptions = localizationOptions.Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_owinOptions.EnableRequestLocalization)
        {
            await next();
            return;
        }

        var result = await _cultureResolver.ResolveAsync(context);

        if (result.Source == AbpRequestCultureSource.QueryString ||
            result.Source == AbpRequestCultureSource.Route)
        {
            AbpRequestCultureCookieHelper.SetCultureCookie(
                context,
                _localizationOptions.CultureName,
                result.Culture,
                result.UICulture
            );
        }

        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = result.Culture;
            CultureInfo.CurrentUICulture = result.UICulture;

            await next();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
