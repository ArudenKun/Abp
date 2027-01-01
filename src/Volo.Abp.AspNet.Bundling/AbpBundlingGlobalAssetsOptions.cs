namespace Volo.Abp.AspNet.Bundling;

/// <summary>
/// Generates global CSS/JS files from configured bundles at application startup,
/// mirroring modern ABP's <c>AbpBundlingGlobalAssetsOptions</c>.
/// </summary>
public class AbpBundlingGlobalAssetsOptions
{
    public bool Enabled { get; set; }

    public string? GlobalStyleBundleName { get; set; }

    public string? GlobalScriptBundleName { get; set; }

    public string JavaScriptFileName { get; set; } = "global.js";

    public string CssFileName { get; set; } = "global.css";
}
