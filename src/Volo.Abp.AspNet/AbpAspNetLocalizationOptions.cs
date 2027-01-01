using Microsoft.AspNetCore.RequestLocalization;

namespace Volo.Abp.AspNet;

/// <summary>
/// Options for resolving the request culture from an OWIN request.
/// </summary>
public class AbpAspNetLocalizationOptions : AbpRequestLocalizationOptions
{
    /// <summary>
    /// Query string, header and cookie key used to specify the culture.
    /// Default: "Abp.Localization.CultureName" (legacy ABP default).
    /// </summary>
    public string CultureName { get; set; } = AbpAspNetConsts.DefaultCultureNameKey;

    /// <summary>Resolve the culture from the query string. Default: true.</summary>
    public bool EnableQueryString { get; set; } = true;

    /// <summary>Resolve the culture from a request header. Default: true.</summary>
    public bool EnableHeader { get; set; } = true;

    /// <summary>Resolve the culture from a cookie. Default: true.</summary>
    public bool EnableCookie { get; set; } = true;

    /// <summary>
    /// Resolve the culture from the <c>Accept-Language</c> header as the last request based source.
    /// Default: true.
    /// </summary>
    public bool EnableBrowserLanguage { get; set; } = true;

    /// <summary>
    /// Fall back to the modern ABP <c>Abp.Localization.DefaultLanguage</c> setting when no request based
    /// source matched. Because modern settings are resolved for the current user/tenant, a user-specific
    /// value is honored as well. Default: true.
    /// </summary>
    public bool EnableDefaultLanguageSetting { get; set; } = true;

    /// <summary>
    /// Culture used when neither the supported languages nor the default language setting produce a culture.
    /// Default: "en".
    /// </summary>
    public string FallbackCulture { get; set; } = AbpAspNetConsts.DefaultFallbackCulture;
}
