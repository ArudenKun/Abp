using System.IO;
using System.Text;
using Microsoft.Extensions.FileProviders;

namespace Volo.Abp.AspNet.Bundling;

internal static class BundleFileInfoExtensions
{
    public static string ReadAsString(this IFileInfo fileInfo)
    {
        using var stream = fileInfo.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }
}
