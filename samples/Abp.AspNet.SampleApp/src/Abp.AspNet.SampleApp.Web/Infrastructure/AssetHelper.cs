using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Mvc;

namespace Abp.AspNet.SampleApp;

public static class AssetHelper
{
    public static string AssetUrl(this UrlHelper urlHelper, string path)
    {
        var physicalPath = HttpContext.Current?.Server?.MapPath(path);
        var version = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath)
            ? File.GetLastWriteTimeUtc(physicalPath!).Ticks.ToString(CultureInfo.InvariantCulture)
            : "0";

        return urlHelper.Content(path) + "?v=" + version;
    }
}
