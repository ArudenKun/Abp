using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.UI.Bundling;

/// <summary>
/// MVC 5 HtmlHelper/UrlHelper equivalents of modern ABP's bundling tag helpers.
/// </summary>
public static class AbpBundlingHtmlHelperExtensions
{
    public static IHtmlString AbpScriptBundle(
        this HtmlHelper htmlHelper,
        string bundleName,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(bundleName, nameof(bundleName));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var files = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        return RenderScriptTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpScriptBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<BundleFile> files,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(files, nameof(files));

        var fileList = files.ToList();
        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterDynamicBundle(
            options.ScriptBundles,
            "script",
            fileList.Select(file => file.FileName),
            bundle => bundle.AddFiles(fileList.ToArray())
        );
        var bundleFiles = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        return RenderScriptTags(
            htmlHelper,
            services,
            manager,
            options,
            bundleFiles,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpScriptBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<string> files,
        object? htmlAttributes = null)
    {
        Check.NotNull(files, nameof(files));

        return AbpScriptBundle(
            htmlHelper,
            files.Select(file => new BundleFile(file)),
            htmlAttributes
        );
    }

    public static IHtmlString AbpScriptBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<Type> contributorTypes,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(contributorTypes, nameof(contributorTypes));

        var typeList = contributorTypes.ToList();
        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterDynamicBundle(
            options.ScriptBundles,
            "script",
            typeList.Select(type => type.FullName ?? type.Name),
            bundle => bundle.AddContributors(typeList.ToArray())
        );
        var files = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        return RenderScriptTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpScript(
        this HtmlHelper htmlHelper,
        string file,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(file, nameof(file));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterSingleFileBundle(options.ScriptBundles, "script", file);
        var files = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        return RenderScriptTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpScript(
        this HtmlHelper htmlHelper,
        Type bundleContributorType,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(bundleContributorType, nameof(bundleContributorType));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterContributorBundle(
            options.ScriptBundles,
            "script-type",
            bundleContributorType
        );
        var files = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        return RenderScriptTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static string AbpScriptUrl(this UrlHelper urlHelper, string file)
    {
        Check.NotNull(urlHelper, nameof(urlHelper));
        Check.NotNullOrWhiteSpace(file, nameof(file));

        var httpContext = urlHelper.RequestContext?.HttpContext;
        var services = GetServices(httpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterSingleFileBundle(options.ScriptBundles, "script", file);
        var files = AsyncHelper.RunSync(() => manager.GetScriptBundleFilesAsync(bundleName));

        var localFile = files.FirstOrDefault(item => !item.IsExternalFile);
        if (localFile == null)
        {
            return urlHelper.Content(file);
        }

        return BuildAssetUrl(urlHelper, manager, localFile.FileName);
    }

    public static IHtmlString AbpStyleBundle(
        this HtmlHelper htmlHelper,
        string bundleName,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(bundleName, nameof(bundleName));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var files = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpStyleBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<BundleFile> files,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(files, nameof(files));

        var fileList = files.ToList();
        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterDynamicBundle(
            options.StyleBundles,
            "style",
            fileList.Select(file => file.FileName),
            bundle => bundle.AddFiles(fileList.ToArray())
        );
        var bundleFiles = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(
            htmlHelper,
            services,
            manager,
            options,
            bundleFiles,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpStyleBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<string> files,
        object? htmlAttributes = null)
    {
        Check.NotNull(files, nameof(files));

        return AbpStyleBundle(
            htmlHelper,
            files.Select(file => new BundleFile(file)),
            htmlAttributes
        );
    }

    public static IHtmlString AbpStyleBundle(
        this HtmlHelper htmlHelper,
        IEnumerable<Type> contributorTypes,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(contributorTypes, nameof(contributorTypes));

        var typeList = contributorTypes.ToList();
        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterDynamicBundle(
            options.StyleBundles,
            "style",
            typeList.Select(type => type.FullName ?? type.Name),
            bundle => bundle.AddContributors(typeList.ToArray())
        );
        var files = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpStyle(
        this HtmlHelper htmlHelper,
        string file,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(file, nameof(file));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterSingleFileBundle(options.StyleBundles, "style", file);
        var files = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    public static IHtmlString AbpStyle(
        this HtmlHelper htmlHelper,
        Type bundleContributorType,
        object? htmlAttributes = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(bundleContributorType, nameof(bundleContributorType));

        var services = GetServices(htmlHelper.ViewContext?.HttpContext);
        var manager = services.GetRequiredService<IBundleManager>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>().Value;
        var bundleName = RegisterContributorBundle(
            options.StyleBundles,
            "style-type",
            bundleContributorType
        );
        var files = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(
            htmlHelper,
            services,
            manager,
            options,
            files,
            htmlAttributes,
            bundleName
        );
    }

    private static IServiceProvider GetServices(HttpContextBase? httpContext)
    {
        var services = AbpMvcRequestServicesHelper.GetRequestServices(httpContext);
        if (services == null)
        {
            throw new AbpException(
                "The current request service provider is not available. " +
                "Bundling helpers must be used during an ABP web request."
            );
        }

        return services;
    }

    private static string RegisterSingleFileBundle(
        BundleConfigurationCollection bundles,
        string prefix,
        string file)
    {
        var normalized = file.Replace('\\', '/');
        var bundleName = $"{prefix}-{normalized}";
        bundles.TryAdd(bundleName, bundle => bundle.AddFiles(file));
        return bundleName;
    }

    private static string RegisterContributorBundle(
        BundleConfigurationCollection bundles,
        string prefix,
        Type bundleContributorType)
    {
        var bundleName = $"{prefix}-{bundleContributorType.FullName}";
        bundles.TryAdd(bundleName, bundle => bundle.AddContributors(bundleContributorType));
        return bundleName;
    }

    private static string RegisterDynamicBundle(
        BundleConfigurationCollection bundles,
        string prefix,
        IEnumerable<string> itemKeys,
        Action<BundleConfiguration> configure)
    {
        var key = string.Join("|", itemKeys);
        var bundleName = $"{prefix}-dynamic-{ComputeMd5(key)}";
        bundles.TryAdd(bundleName, configure);
        return bundleName;
    }

    private static string ComputeMd5(string value)
    {
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(value ?? string.Empty));
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
    }

    private static bool ShouldDefer(
        AbpBundlingOptions options,
        string bundleName,
        string? fileName)
    {
        if (options.DeferScriptsByDefault)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var file = fileName!;
        var normalizedFile = "~/" + file.TrimStart('~', '/');
        foreach (var item in options.DeferScripts)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            if (string.Equals(item, bundleName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item, file, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item, normalizedFile, StringComparison.OrdinalIgnoreCase) ||
                file.StartsWith(item, StringComparison.OrdinalIgnoreCase) ||
                normalizedFile.StartsWith(item, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ShouldPreload(AbpBundlingOptions options, string fileName)
    {
        if (options.PreloadStylesByDefault)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var normalizedFile = "~/" + fileName.Replace('\\', '/').TrimStart('~', '/');
        foreach (var item in options.PreloadStyles)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            if (string.Equals(item, fileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item, normalizedFile, StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith(item, StringComparison.OrdinalIgnoreCase) ||
                normalizedFile.StartsWith(item, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static IHtmlString RenderScriptTags(
        HtmlHelper htmlHelper,
        IServiceProvider services,
        IBundleManager manager,
        AbpBundlingOptions options,
        IReadOnlyList<BundleFile> files,
        object? htmlAttributes,
        string bundleName)
    {
        var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext);
        var attributes = NormalizeBooleanAttribute(
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes),
            "defer"
        );
        var webRootFileProvider = services.GetService<IAbpWebRootFileProvider>();
        var logger = services.GetService<ILoggerFactory>()?
            .CreateLogger(typeof(AbpBundlingHtmlHelperExtensions).FullName!);
        var builder = new StringBuilder();

        foreach (var file in files)
        {
            if (!CanRenderFile(file, options, webRootFileProvider, out var missingMessage))
            {
                if (missingMessage != null)
                {
                    LogMissingFile(logger, file.FileName, bundleName);
                    AppendMissingFileError(builder, file.FileName, bundleName);
                }

                continue;
            }

            var src = file.IsExternalFile
                ? file.FileName
                : BuildAssetUrl(urlHelper, manager, file.FileName);

            var tag = new TagBuilder("script");
            tag.MergeAttribute("src", src);
            if (ShouldDefer(options, bundleName, file.FileName))
            {
                tag.MergeAttribute("defer", "defer");
            }

            tag.MergeAttributes(attributes, replaceExisting: false);
            builder.AppendLine(tag.ToString(TagRenderMode.Normal));
        }

        return MvcHtmlString.Create(builder.ToString());
    }

    private static IHtmlString RenderStyleTags(
        HtmlHelper htmlHelper,
        IServiceProvider services,
        IBundleManager manager,
        AbpBundlingOptions options,
        IReadOnlyList<BundleFile> files,
        object? htmlAttributes,
        string bundleName)
    {
        var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext);
        var attributes = HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes);
        var webRootFileProvider = services.GetService<IAbpWebRootFileProvider>();
        var logger = services.GetService<ILoggerFactory>()?
            .CreateLogger(typeof(AbpBundlingHtmlHelperExtensions).FullName!);
        var builder = new StringBuilder();

        foreach (var file in files)
        {
            if (!CanRenderFile(file, options, webRootFileProvider, out var missingMessage))
            {
                if (missingMessage != null)
                {
                    LogMissingFile(logger, file.FileName, bundleName);
                    AppendMissingFileError(builder, file.FileName, bundleName);
                }

                continue;
            }

            var href = file.IsExternalFile
                ? file.FileName
                : BuildAssetUrl(urlHelper, manager, file.FileName);

            var tag = new TagBuilder("link");
            if (ShouldPreload(options, file.FileName))
            {
                tag.MergeAttribute("rel", "preload");
                tag.MergeAttribute("href", href);
                tag.MergeAttribute("as", "style");
                if (!attributes.ContainsKey("onload"))
                {
                    tag.MergeAttribute("onload", "__ABP_PRELOAD_ONLOAD__");
                }
            }
            else
            {
                tag.MergeAttribute("rel", "stylesheet");
                tag.MergeAttribute("href", href);
            }

            tag.MergeAttributes(attributes, replaceExisting: false);
            builder.AppendLine(
                tag.ToString(TagRenderMode.SelfClosing)
                    .Replace("__ABP_PRELOAD_ONLOAD__", "this.rel='stylesheet'")
            );
        }

        return MvcHtmlString.Create(builder.ToString());
    }

    private static bool CanRenderFile(
        BundleFile file,
        AbpBundlingOptions options,
        IAbpWebRootFileProvider? webRootFileProvider,
        out string? missingMessage)
    {
        missingMessage = null;
        if (file.IsExternalFile || IsGeneratedBundleFile(file.FileName, options))
        {
            return true;
        }

        if (webRootFileProvider == null)
        {
            return true;
        }

        var fileInfo = webRootFileProvider.GetFileInfo(file.FileName);
        if (!fileInfo.Exists || fileInfo.IsDirectory)
        {
            missingMessage = "missing";
            return false;
        }

        return fileInfo.Length > 0;
    }

    private static bool IsGeneratedBundleFile(string fileName, AbpBundlingOptions options)
    {
        var folder = options.BundleFolderName.Trim('/');
        if (string.IsNullOrEmpty(folder))
        {
            return false;
        }

        var normalized = fileName.Replace('\\', '/').TrimStart('~', '/');
        return normalized.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static IDictionary<string, object> NormalizeBooleanAttribute(
        IDictionary<string, object> attributes,
        string name)
    {
        if (attributes.TryGetValue(name, out var value) && value is bool booleanValue)
        {
            if (booleanValue)
            {
                attributes[name] = name;
            }
            else
            {
                attributes.Remove(name);
            }
        }

        return attributes;
    }

    private static void LogMissingFile(
        ILogger? logger,
        string fileName,
        string bundleName)
    {
        logger?.LogError(
            "Could not find the bundle file '{FileName}' for the bundle '{BundleName}'!",
            fileName,
            bundleName
        );
    }

    private static void AppendMissingFileError(
        StringBuilder builder,
        string fileName,
        string bundleName)
    {
        var message =
            $"Could not find the bundle file '{fileName}' for the bundle '{bundleName}'!";
        var escaped = message
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", string.Empty)
            .Replace("\n", " ");

        builder.Append("<script>console.log(\"%c")
            .Append(escaped)
            .Append("\", 'background: yellow; color: black; font-size:20px;');</script>")
            .AppendLine();
    }

    private static string BuildAssetUrl(UrlHelper urlHelper, IBundleManager manager, string fileName)
    {
        if (fileName.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith("//", StringComparison.Ordinal))
        {
            return fileName;
        }

        var isBundled = manager is AbpBundleManager bundleManager &&
                        bundleManager.IsBundlingEnabled();
        var contentPath = fileName.StartsWith("/", StringComparison.Ordinal) &&
                          !fileName.StartsWith("//", StringComparison.Ordinal)
            ? "~" + fileName
            : fileName;
        var contentUrl = urlHelper.Content(contentPath);

        if (isBundled || IsRawWebRootAsset(fileName))
        {
            return contentUrl;
        }

        return AppendVersion(urlHelper, fileName, contentUrl);
    }

    private static bool IsRawWebRootAsset(string fileName)
    {
        var normalized = fileName.Replace('\\', '/').TrimStart('~', '/');
        if (normalized.Length == 0)
        {
            return false;
        }

        // Co-located view scripts keep their last-write version query; all other local
        // assets are served from the ASP.NET Core-style wwwroot web root without cache busting.
        return !normalized.StartsWith("Views/", StringComparison.OrdinalIgnoreCase);
    }

    private static string AppendVersion(UrlHelper urlHelper, string fileName, string contentUrl)
    {
        var queryIndex = contentUrl.IndexOf('?');
        var path = queryIndex >= 0 ? contentUrl.Substring(0, queryIndex) : contentUrl;
        var physicalPath = urlHelper.RequestContext?.HttpContext?.Server?.MapPath(path);
        if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
        {
            physicalPath = HttpContext.Current?.Server?.MapPath(path);
        }

        var version = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath)
            ? File.GetLastWriteTimeUtc(physicalPath!).Ticks.ToString(CultureInfo.InvariantCulture)
            : "0";

        return contentUrl + (queryIndex >= 0 ? "&" : "?") + "v=" + version;
    }
}
