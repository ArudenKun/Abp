using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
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
            manager,
            files,
            htmlAttributes,
            ShouldDefer(options, bundleName)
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
            manager,
            files,
            htmlAttributes,
            ShouldDefer(options, file)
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
            manager,
            files,
            htmlAttributes,
            ShouldDefer(options, bundleName)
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
        var files = AsyncHelper.RunSync(() => manager.GetStyleBundleFilesAsync(bundleName));

        return RenderStyleTags(htmlHelper, manager, files, htmlAttributes);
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

        return RenderStyleTags(htmlHelper, manager, files, htmlAttributes);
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

        return RenderStyleTags(htmlHelper, manager, files, htmlAttributes);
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

    private static bool ShouldDefer(AbpBundlingOptions options, string nameOrFile)
    {
        if (options.DeferScriptsByDefault)
        {
            return true;
        }

        return options.DeferScripts.Any(item =>
            string.Equals(item, nameOrFile, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(item, "~/" + nameOrFile.TrimStart('/'), StringComparison.OrdinalIgnoreCase)
        );
    }

    private static IHtmlString RenderScriptTags(
        HtmlHelper htmlHelper,
        IBundleManager manager,
        IReadOnlyList<BundleFile> files,
        object? htmlAttributes,
        bool defer)
    {
        var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext);
        var attributes = HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes);
        var builder = new StringBuilder();

        foreach (var file in files)
        {
            var src = file.IsExternalFile
                ? file.FileName
                : BuildAssetUrl(urlHelper, manager, file.FileName);

            var tag = new TagBuilder("script");
            tag.MergeAttribute("src", src);
            if (defer)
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
        IBundleManager manager,
        IReadOnlyList<BundleFile> files,
        object? htmlAttributes)
    {
        var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext);
        var attributes = HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes);
        var builder = new StringBuilder();

        foreach (var file in files)
        {
            var href = file.IsExternalFile
                ? file.FileName
                : BuildAssetUrl(urlHelper, manager, file.FileName);

            var tag = new TagBuilder("link");
            tag.MergeAttribute("rel", "stylesheet");
            tag.MergeAttribute("href", href);
            tag.MergeAttributes(attributes, replaceExisting: false);
            builder.AppendLine(tag.ToString(TagRenderMode.SelfClosing));
        }

        return MvcHtmlString.Create(builder.ToString());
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

        if (isBundled || IsContentAsset(fileName))
        {
            return contentUrl;
        }

        return AppendVersion(urlHelper, fileName, contentUrl);
    }

    private static bool IsContentAsset(string fileName)
    {
        var normalized = fileName.Replace('\\', '/').TrimStart('~', '/');
        return normalized.StartsWith("Content/", StringComparison.OrdinalIgnoreCase);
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
