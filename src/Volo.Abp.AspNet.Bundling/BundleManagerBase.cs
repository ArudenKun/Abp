using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Hosting;

namespace Volo.Abp.AspNet.Bundling;

public interface IBundleManager
{
    Task<IReadOnlyList<BundleFile>> GetStyleBundleFilesAsync(string bundleName);

    Task<IReadOnlyList<BundleFile>> GetScriptBundleFilesAsync(string bundleName);
}

public abstract class BundleManagerBase : IBundleManager
{
    public ILogger<BundleManagerBase> Logger { get; set; }

    protected readonly AbpBundlingOptions Options;
    protected readonly AbpBundleContributorOptions ContributorOptions;
    protected readonly IScriptBundler ScriptBundler;
    protected readonly IStyleBundler StyleBundler;
    protected readonly IServiceProvider ServiceProvider;
    protected readonly IBundleCache BundleCache;
    protected readonly IBundleStore BundleStore;
    protected readonly IAbpWebRootFileProvider WebRootFileProvider;
    protected readonly IWebRequestResources RequestResources;

    protected BundleManagerBase(
        IOptions<AbpBundlingOptions> options,
        IOptions<AbpBundleContributorOptions> contributorOptions,
        IScriptBundler scriptBundler,
        IStyleBundler styleBundler,
        IServiceProvider serviceProvider,
        IBundleCache bundleCache,
        IBundleStore bundleStore,
        IAbpWebRootFileProvider webRootFileProvider,
        IWebRequestResources requestResources)
    {
        Options = options.Value;
        ContributorOptions = contributorOptions.Value;
        ScriptBundler = scriptBundler;
        StyleBundler = styleBundler;
        ServiceProvider = serviceProvider;
        BundleCache = bundleCache;
        BundleStore = bundleStore;
        WebRootFileProvider = webRootFileProvider;
        RequestResources = requestResources;
        Logger = NullLogger<BundleManagerBase>.Instance;
    }

    public virtual async Task<IReadOnlyList<BundleFile>> GetStyleBundleFilesAsync(string bundleName)
    {
        return await GetBundleFilesAsync(Options.StyleBundles, bundleName, StyleBundler);
    }

    public virtual async Task<IReadOnlyList<BundleFile>> GetScriptBundleFilesAsync(string bundleName)
    {
        return await GetBundleFilesAsync(Options.ScriptBundles, bundleName, ScriptBundler);
    }

    protected virtual async Task<IReadOnlyList<BundleFile>> GetBundleFilesAsync(
        BundleConfigurationCollection bundles,
        string bundleName,
        IBundler bundler)
    {
        var files = new List<BundleFile>();
        var contributors = GetContributors(bundles, bundleName);
        var bundleFiles = await GetBundleFilesAsync(contributors);
        var dynamicResources = await GetDynamicResourcesAsync(contributors);

        if (!IsBundlingEnabled())
        {
            return bundleFiles.Union(dynamicResources).ToList();
        }

        var localBundleFiles = new List<string>();
        foreach (var bundleFile in bundleFiles)
        {
            if (!bundleFile.IsExternalFile)
            {
                localBundleFiles.Add(bundleFile.FileName);
            }
            else
            {
                if (localBundleFiles.Count != 0)
                {
                    files.AddRange(AddToBundleCache(bundleName, bundler, localBundleFiles).Files);
                    localBundleFiles.Clear();
                }

                files.Add(bundleFile);
            }
        }

        if (localBundleFiles.Count != 0)
        {
            files.AddRange(AddToBundleCache(bundleName, bundler, localBundleFiles).Files);
        }

        return files.Union(dynamicResources).ToList();
    }

    private BundleCacheItem AddToBundleCache(
        string bundleName,
        IBundler bundler,
        List<string> bundleFiles)
    {
        var bundleRelativePath =
            Options.BundleFolderName.Trim('/').EnsureEndsWith('/') +
            bundleName + "." + CreateHash(string.Join("|", bundleFiles)) + "." + bundler.FileExtension;

        return BundleCache.GetOrAdd(bundleRelativePath, () =>
        {
            var cacheValue = new BundleCacheItem(
                new List<BundleFile> { new BundleFile("/" + bundleRelativePath) }
            );

            if (Options.WatchSourceFiles)
            {
                WatchChanges(cacheValue, bundleFiles, bundleRelativePath);
            }

            var bundleResult = bundler.Bundle(
                new BundlerContext(
                    bundleRelativePath,
                    bundleFiles,
                    IsMinificationEnabled()
                )
            );

            SaveBundleResult(bundleRelativePath, bundleResult);
            return cacheValue;
        });
    }

    private void WatchChanges(
        BundleCacheItem cacheValue,
        List<string> files,
        string bundleRelativePath)
    {
        lock (cacheValue.WatchDisposeHandles)
        {
            foreach (var file in files)
            {
                var watchDisposeHandle = GetFileProvider().Watch(file).RegisterChangeCallback(
                    _ =>
                    {
                        lock (cacheValue.WatchDisposeHandles)
                        {
                            cacheValue.WatchDisposeHandles.ForEach(handle => handle.Dispose());
                            cacheValue.WatchDisposeHandles.Clear();
                        }

                        BundleCache.Remove(bundleRelativePath);
                        BundleStore.Remove("/" + bundleRelativePath);
                    },
                    null
                );

                cacheValue.WatchDisposeHandles.Add(watchDisposeHandle);
            }
        }
    }

    protected virtual void SaveBundleResult(string bundleRelativePath, BundleResult bundleResult)
    {
        BundleStore.Set("/" + bundleRelativePath, bundleResult.Content);
    }

    public abstract bool IsBundlingEnabled();

    public abstract bool IsMinificationEnabled();

    protected virtual async Task<List<BundleFile>> GetBundleFilesAsync(
        List<IBundleContributor> contributors)
    {
        var context = CreateBundleConfigurationContext();

        foreach (var contributor in contributors)
        {
            await contributor.PreConfigureBundleAsync(context);
        }

        foreach (var contributor in contributors)
        {
            await contributor.ConfigureBundleAsync(context);
        }

        foreach (var contributor in contributors)
        {
            await contributor.PostConfigureBundleAsync(context);
        }

        return RequestResources.TryAdd(context.Files);
    }

    protected virtual async Task<List<BundleFile>> GetDynamicResourcesAsync(
        List<IBundleContributor> contributors)
    {
        var context = CreateBundleConfigurationContext();

        foreach (var contributor in contributors)
        {
            await contributor.ConfigureDynamicResourcesAsync(context);
        }

        return RequestResources.TryAdd(context.Files);
    }

    protected virtual BundleConfigurationContext CreateBundleConfigurationContext()
    {
        return new BundleConfigurationContext(
            ServiceProvider,
            GetFileProvider(),
            Options.Parameters
        );
    }

    protected virtual IFileProvider GetFileProvider()
    {
        return WebRootFileProvider;
    }

    protected virtual List<IBundleContributor> GetContributors(
        BundleConfigurationCollection bundles,
        string bundleName)
    {
        var contributors = new List<IBundleContributor>();
        AddContributorsWithBaseBundles(contributors, bundles, bundleName);

        for (var i = 0; i < contributors.Count; ++i)
        {
            var extensions = ContributorOptions.Extensions(contributors[i].GetType()).GetAll();
            if (extensions.Count > 0)
            {
                contributors.InsertRange(i + 1, extensions);
                i += extensions.Count;
            }
        }

        return contributors;
    }

    protected virtual void AddContributorsWithBaseBundles(
        List<IBundleContributor> contributors,
        BundleConfigurationCollection bundles,
        string bundleName)
    {
        var bundleConfiguration = bundles.Get(bundleName);

        foreach (var baseBundleName in bundleConfiguration.BaseBundles)
        {
            AddContributorsWithBaseBundles(contributors, bundles, baseBundleName);
        }

        var selfContributors = bundleConfiguration.Contributors.GetAll();
        if (selfContributors.Count > 0)
        {
            contributors.AddRange(selfContributors);
        }
    }

    private static string CreateHash(string value)
    {
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(value ?? string.Empty));
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToUpperInvariant();
    }
}

public class AbpBundleManager : BundleManagerBase
{
    public AbpBundleManager(
        IOptions<AbpBundlingOptions> options,
        IOptions<AbpBundleContributorOptions> contributorOptions,
        IScriptBundler scriptBundler,
        IStyleBundler styleBundler,
        IServiceProvider serviceProvider,
        IBundleCache bundleCache,
        IBundleStore bundleStore,
        IAbpWebRootFileProvider webRootFileProvider,
        IWebRequestResources requestResources)
        : base(
            options,
            contributorOptions,
            scriptBundler,
            styleBundler,
            serviceProvider,
            bundleCache,
            bundleStore,
            webRootFileProvider,
            requestResources)
    {
    }

    public override bool IsBundlingEnabled()
    {
        switch (Options.Mode)
        {
            case BundlingMode.None:
                return false;
            case BundlingMode.Bundle:
            case BundlingMode.BundleAndMinify:
                return true;
            case BundlingMode.Auto:
                return !AbpAspNetHostEnvironment.IsDevelopment();
            default:
                throw new AbpException($"Unhandled {nameof(BundlingMode)}: {Options.Mode}");
        }
    }

    public override bool IsMinificationEnabled()
    {
        switch (Options.Mode)
        {
            case BundlingMode.None:
            case BundlingMode.Bundle:
                return false;
            case BundlingMode.BundleAndMinify:
                return true;
            case BundlingMode.Auto:
                return !AbpAspNetHostEnvironment.IsDevelopment();
            default:
                throw new AbpException($"Unhandled {nameof(BundlingMode)}: {Options.Mode}");
        }
    }
}
