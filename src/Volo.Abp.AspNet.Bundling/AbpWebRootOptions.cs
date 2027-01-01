namespace Volo.Abp.AspNet.Bundling;

/// <summary>
/// Configures the physical web root used for static assets, mirroring ASP.NET Core's
/// <c>wwwroot</c> convention for MVC 5 applications.
/// </summary>
public class AbpWebRootOptions
{
    /// <summary>
    /// Path of the web root relative to the application physical root, or an absolute path.
    /// Default: "wwwroot".
    /// </summary>
    public string WebRootPath { get; set; } = "wwwroot";
}
