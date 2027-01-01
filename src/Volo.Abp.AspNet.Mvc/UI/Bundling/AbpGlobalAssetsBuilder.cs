using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.Bundling.Styles;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.UI.Bundling;

/// <summary>
/// Builds the configured global style/script files and registers them in ABP's dynamic
/// virtual file provider so they can be requested from the web root (for example /global.css).
/// </summary>
public class AbpGlobalAssetsBuilder
{
    protected AbpBundlingOptions BundlingOptions { get; }

    protected IBundleManager BundleManager { get; }

    protected IAbpWebRootFileProvider WebRootFileProvider { get; }

    protected IBundleStore BundleStore { get; }

    protected IDynamicFileProvider DynamicFileProvider { get; }

    protected ILogger<AbpGlobalAssetsBuilder> Logger { get; }

    public AbpGlobalAssetsBuilder(
        IOptions<AbpBundlingOptions> bundlingOptions,
        IBundleManager bundleManager,
        IAbpWebRootFileProvider webRootFileProvider,
        IBundleStore bundleStore,
        IDynamicFileProvider dynamicFileProvider,
        ILogger<AbpGlobalAssetsBuilder> logger)
    {
        BundlingOptions = bundlingOptions.Value;
        BundleManager = bundleManager;
        WebRootFileProvider = webRootFileProvider;
        BundleStore = bundleStore;
        DynamicFileProvider = dynamicFileProvider;
        Logger = logger;
    }

    public virtual async Task BuildAsync()
    {
        var options = BundlingOptions.GlobalAssets;
        if (!options.Enabled)
        {
            return;
        }

        var isBundlingEnabled = BundleManager is AbpBundleManager abpBundleManager &&
                                abpBundleManager.IsBundlingEnabled();

        if (!string.IsNullOrWhiteSpace(options.GlobalStyleBundleName))
        {
            var styleFiles = await BundleManager.GetStyleBundleFilesAsync(
                options.GlobalStyleBundleName!
            );
            var styles = await BuildStylesAsync(styleFiles, options.CssFileName, isBundlingEnabled);
            AddOrUpdateDynamicFile(options.CssFileName, styles);
        }

        if (!string.IsNullOrWhiteSpace(options.GlobalScriptBundleName))
        {
            var scriptFiles = await BundleManager.GetScriptBundleFilesAsync(
                options.GlobalScriptBundleName!
            );
            var scripts = await BuildScriptsAsync(
                scriptFiles,
                options.JavaScriptFileName,
                isBundlingEnabled
            );
            AddOrUpdateDynamicFile(options.JavaScriptFileName, scripts);
        }
    }

    protected virtual async Task<string> BuildStylesAsync(
        System.Collections.Generic.IReadOnlyList<BundleFile> files,
        string cssFileName,
        bool isBundlingEnabled)
    {
        var builder = new StringBuilder();
        var destinationPath = GetPhysicalTargetPath(cssFileName);

        foreach (var file in files)
        {
            var content = await ReadFileContentAsync(file);
            if (content == null)
            {
                continue;
            }

            if (!isBundlingEnabled)
            {
                var sourcePath = GetPhysicalTargetPath(file.FileName);
                content = CssRelativePath.Adjust(content, sourcePath, destinationPath);
                builder.Append("/*").Append(file.FileName).AppendLine("*/")
                    .AppendLine(content)
                    .AppendLine();
            }
            else
            {
                builder.AppendLine(content).AppendLine();
            }
        }

        return builder.ToString();
    }

    protected virtual async Task<string> BuildScriptsAsync(
        System.Collections.Generic.IReadOnlyList<BundleFile> files,
        string javaScriptFileName,
        bool isBundlingEnabled)
    {
        var builder = new StringBuilder();

        foreach (var file in files)
        {
            var content = await ReadFileContentAsync(file);
            if (content == null)
            {
                continue;
            }

            content = content.TrimEnd();
            if (!content.EndsWith(";", StringComparison.Ordinal))
            {
                content += ";";
            }

            if (!isBundlingEnabled)
            {
                builder.AppendLine(content).AppendLine();
            }
            else
            {
                builder.Append("//").AppendLine(file.FileName)
                    .AppendLine(content)
                    .AppendLine();
            }
        }

        return builder.ToString();
    }

    protected virtual async Task<string?> ReadFileContentAsync(BundleFile file)
    {
        if (file.IsExternalFile)
        {
            return null;
        }

        if (BundleStore.TryGet(file.FileName, out var bundledContent) &&
            bundledContent != null)
        {
            return bundledContent;
        }

        var fileInfo = WebRootFileProvider.GetFileInfo(file.FileName);
        if (!fileInfo.Exists || fileInfo.IsDirectory)
        {
            Logger.LogError("Could not find the file: {FileName}", file.FileName);
            return null;
        }

        using var stream = fileInfo.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync();
    }

    protected virtual string GetPhysicalTargetPath(string fileName)
    {
        var normalized = fileName.Replace('\\', '/').TrimStart('~', '/');
        return Path.Combine(
            WebRootFileProvider.RootPath,
            normalized.Replace('/', Path.DirectorySeparatorChar)
        );
    }

    protected virtual void AddOrUpdateDynamicFile(string fileName, string content)
    {
        var normalized = fileName.Replace('\\', '/').TrimStart('~', '/');
        var dynamicPath = "/wwwroot/" + normalized;
        var file = new InMemoryFileInfo(
            dynamicPath,
            Encoding.UTF8.GetBytes(content),
            normalized.Split('/').Last()
        );
        DynamicFileProvider.AddOrUpdate(file);
    }
}
