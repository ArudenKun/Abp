namespace Volo.Abp.AspNet;

/// <summary>
/// Constants shared by the ASP.NET (OWIN / .NET Framework) integration packages.
/// </summary>
public static class AbpAspNetConsts
{
    /// <summary>
    /// OWIN environment key used by Microsoft.Owin.Host.SystemWeb to store the OWIN environment
    /// in <see cref="System.Web.HttpContext.Items"/>.
    /// </summary>
    public const string OwinEnvironmentKey = "owin.Environment";

    /// <summary>
    /// OWIN environment key under which the per-request <see cref="System.IServiceProvider"/> is stored.
    /// </summary>
    public const string RequestServicesKey = "abp.RequestServices";

    /// <summary>
    /// Default query string, route, header and cookie key used to resolve the tenant identifier
    /// or name, matching modern ABP (<c>__tenant</c>).
    /// </summary>
    public const string DefaultTenantIdResolveKey = "__tenant";

    public const string DefaultCultureNameKey = "Abp.Localization.CultureName";

    public const string DefaultFallbackCulture = "en";

    /// <summary>
    /// <see cref="System.Web.HttpContext.Items"/> key set when an exception has already been logged
    /// by an MVC/Web API exception filter, so later global handlers do not log it twice.
    /// </summary>
    public const string ExceptionLoggedItemsKey = "__AbpExceptionLogged";

    /// <summary>
    /// <see cref="System.Web.HttpContext.Items"/> key set when an unhandled exception has been
    /// transferred to the configured HTML error page, preventing recursive transfers.
    /// </summary>
    public const string ErrorPageTransferItemsKey = "__AbpErrorPageTransfer";
}
