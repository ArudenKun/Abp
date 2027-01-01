namespace Volo.Abp.AspNet.WebApi.Swagger;

public class AbpSwaggerOptions
{
    public bool IsEnabled { get; set; } = true;

    public string Title { get; set; } = "ABP API";

    public string Version { get; set; } = "v1";

    public string? XmlCommentsPath { get; set; }

    /// <summary>
    /// URL path that redirects to the Swagger UI. The Swagger UI itself is served at swagger/ui/index.
    /// </summary>
    public string UiRedirectPath { get; set; } = "/swagger";

    public string UiIndexPath { get; set; } = "/swagger/ui/index";

    /// <summary>
    /// Injects a script that sends the anti-forgery RequestVerificationToken header for
    /// unsafe Swagger UI requests. Default: true.
    /// </summary>
    public bool EnableAntiForgerySupport { get; set; } = true;
}
