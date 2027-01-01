using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Routing;
using Microsoft.Extensions.Options;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc.Localization;

/// <summary>
/// Route constraint that only matches culture segments configured in
/// <see cref="AbpLocalizationOptions.Languages"/>.
/// </summary>
public class AbpCultureRouteConstraint : IRouteConstraint
{
    protected AbpLocalizationOptions LocalizationOptions { get; }

    public AbpCultureRouteConstraint(IOptions<AbpLocalizationOptions> localizationOptions)
    {
        LocalizationOptions = Check.NotNull(localizationOptions, nameof(localizationOptions)).Value;
    }

    public virtual bool Match(
        HttpContextBase? httpContext,
        Route? route,
        string parameterName,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        if (values == null ||
            !values.TryGetValue(parameterName, out var value) ||
            value == null)
        {
            return false;
        }

        var cultureValue = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(cultureValue))
        {
            return false;
        }

        var languages = LocalizationOptions.Languages;
        if (languages == null || languages.Count == 0)
        {
            return routeDirection == RouteDirection.UrlGeneration;
        }

        return languages.Any(language =>
            string.Equals(
                language.CultureName,
                cultureValue,
                StringComparison.OrdinalIgnoreCase
            )
        );
    }
}
