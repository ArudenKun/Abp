namespace Microsoft.AspNetCore.RequestLocalization;

/// <summary>
/// Options for request localization on ASP.NET (.NET Framework / OWIN).
/// Mirrors the modern ABP <c>AbpRequestLocalizationOptions</c> route-based culture switch.
/// </summary>
public class AbpRequestLocalizationOptions
{
    /// <summary>
    /// Enables culture detection from route data (e.g. /{culture}/page).
    /// Default value: false.
    /// </summary>
    public bool UseRouteBasedCulture { get; set; }
}
