using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.Extensions;

/// <summary>
/// URL helper extensions for versioning view-specific assets.
/// </summary>
public static class AbpUrlHelperExtensions
{
    /// <summary>
    /// Appends a cache-busting query string based on the last write time of the mapped file.
    /// </summary>
    public static string AssetUrl(this UrlHelper urlHelper, string path)
    {
        var physicalPath = HttpContext.Current?.Server?.MapPath(path);
        var version = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath)
            ? File.GetLastWriteTimeUtc(physicalPath!).Ticks.ToString(CultureInfo.InvariantCulture)
            : "0";

        return urlHelper.Content(path) + "?v=" + version;
    }
}
