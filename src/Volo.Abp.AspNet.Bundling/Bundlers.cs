using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Bundling.Styles;
using Volo.Abp.Minify;
using Volo.Abp.Minify.Scripts;
using Volo.Abp.Minify.Styles;

namespace Volo.Abp.AspNet.Bundling;

public class BundleResult
{
    public string Content { get; }

    public BundleResult(string content)
    {
        Content = content;
    }
}

public interface IBundlerContext
{
    string BundleRelativePath { get; }

    IReadOnlyList<string> ContentFiles { get; }

    bool IsMinificationEnabled { get; }
}

public class BundlerContext : IBundlerContext
{
    public string BundleRelativePath { get; }

    public IReadOnlyList<string> ContentFiles { get; }

    public bool IsMinificationEnabled { get; }

    public BundlerContext(
        string bundleRelativePath,
        IReadOnlyList<string> contentFiles,
        bool isMinificationEnabled)
    {
        BundleRelativePath = bundleRelativePath;
        ContentFiles = contentFiles;
        IsMinificationEnabled = isMinificationEnabled;
    }
}

public interface IBundler
{
    string FileExtension { get; }

    BundleResult Bundle(IBundlerContext context);
}

public abstract class BundlerBase : IBundler
{
    private static readonly string[] MinFileSuffixes = { "min", "prod" };

    public ILogger<BundlerBase> Logger { get; set; }

    protected IMinifier Minifier { get; }

    protected AbpBundlingOptions BundlingOptions { get; }

    protected IAbpWebRootFileProvider FileProvider { get; }

    protected BundlerBase(
        IMinifier minifier,
        IOptions<AbpBundlingOptions> bundlingOptions,
        IAbpWebRootFileProvider fileProvider)
    {
        Minifier = minifier;
        BundlingOptions = bundlingOptions.Value;
        FileProvider = fileProvider;
        Logger = NullLogger<BundlerBase>.Instance;
    }

    public abstract string FileExtension { get; }

    public virtual BundleResult Bundle(IBundlerContext context)
    {
        var builder = new StringBuilder();

        foreach (var file in context.ContentFiles)
        {
            var content = GetFileContentConsideringMinification(context, file);
            content = ProcessBeforeAddingToTheBundle(context, file, content);
            builder.Append(content);
        }

        return new BundleResult(builder.ToString());
    }

    private string GetFileContentConsideringMinification(IBundlerContext context, string fileName)
    {
        var isIgnored = BundlingOptions.MinificationIgnoredFiles.Contains(fileName);
        var isMinFile = IsMinFile(fileName);

        if (!context.IsMinificationEnabled || isIgnored || isMinFile)
        {
            return GetFileInfo(context, fileName).ReadAsString();
        }

        var minFileInfo = GetMinFileInfoOrNull(fileName);
        if (minFileInfo != null)
        {
            return minFileInfo.ReadAsString();
        }

        var content = GetFileInfo(context, fileName).ReadAsString();

        try
        {
            return Minifier.Minify(content, context.BundleRelativePath, fileName);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Unable to minify the file: {FileName}. Returning original content.",
                fileName
            );
            return content;
        }
    }

    protected virtual IFileInfo GetFileInfo(IBundlerContext context, string filePath)
    {
        var fileInfo = FileProvider.GetFileInfo(filePath);
        if (!fileInfo.Exists)
        {
            throw new AbpException($"Could not find file '{filePath}'");
        }

        return fileInfo;
    }

    protected virtual bool IsMinFile(string fileName)
    {
        foreach (var suffix in MinFileSuffixes)
        {
            if (fileName.EndsWith($".{suffix}.{FileExtension}", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    protected virtual IFileInfo? GetMinFileInfoOrNull(string filePath)
    {
        var extension = "." + FileExtension;
        if (!filePath.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var withoutExtension = filePath.Substring(0, filePath.Length - extension.Length);

        foreach (var suffix in MinFileSuffixes)
        {
            var minFileInfo = FileProvider.GetFileInfo($"{withoutExtension}.{suffix}{extension}");
            if (minFileInfo.Exists)
            {
                return minFileInfo;
            }
        }

        return null;
    }

    protected virtual string ProcessBeforeAddingToTheBundle(
        IBundlerContext context,
        string filePath,
        string fileContent)
    {
        return fileContent;
    }
}

public interface IScriptBundler : IBundler
{
}

public class ScriptBundler : BundlerBase, IScriptBundler
{
    public override string FileExtension => "js";

    public ScriptBundler(
        IJavascriptMinifier minifier,
        IOptions<AbpBundlingOptions> bundlingOptions,
        IAbpWebRootFileProvider fileProvider)
        : base(minifier, bundlingOptions, fileProvider)
    {
    }

    protected override string ProcessBeforeAddingToTheBundle(
        IBundlerContext context,
        string filePath,
        string fileContent)
    {
        var trimmed = fileContent.TrimEnd();
        if (trimmed.EndsWith(";", StringComparison.Ordinal))
        {
            return trimmed + Environment.NewLine;
        }

        // Put the terminator on its own line so trailing line comments cannot swallow it.
        return trimmed + Environment.NewLine + ";" + Environment.NewLine;
    }
}

public interface IStyleBundler : IBundler
{
}

public class StyleBundler : BundlerBase, IStyleBundler
{
    public override string FileExtension => "css";

    public StyleBundler(
        ICssMinifier minifier,
        IOptions<AbpBundlingOptions> bundlingOptions,
        IAbpWebRootFileProvider fileProvider)
        : base(minifier, bundlingOptions, fileProvider)
    {
    }

    protected override string ProcessBeforeAddingToTheBundle(
        IBundlerContext context,
        string filePath,
        string fileContent)
    {
        return CssRelativePath.Adjust(
            fileContent,
            GetAbsolutePath(filePath),
            GetAbsolutePath(context.BundleRelativePath)
        );
    }

    private string GetAbsolutePath(string relativePath)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(relativePath);
        return Path.Combine(
            FileProvider.RootPath,
            normalized.Replace('/', Path.DirectorySeparatorChar)
        );
    }
}
