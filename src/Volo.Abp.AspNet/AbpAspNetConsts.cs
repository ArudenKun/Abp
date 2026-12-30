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

    public const string DefaultTenantIdResolveKey = "Abp.TenantId";

    public const string DefaultCultureNameKey = "Abp.Localization.CultureName";

    public const string DefaultFallbackCulture = "en";
}
