using System;
using System.Linq;
using Volo.Abp;

namespace Volo.Abp.AspNet.Bundling;

public static class BundleConfigurationExtensions
{
    public static BundleConfiguration AddFiles(this BundleConfiguration bundle, params string[] files)
    {
        bundle.Contributors.AddFiles(files);
        return bundle;
    }

    public static BundleConfiguration AddFiles(this BundleConfiguration bundle, params BundleFile[] files)
    {
        bundle.Contributors.AddFiles(files);
        return bundle;
    }

    public static BundleConfiguration AddExternalFiles(this BundleConfiguration bundle, params string[] files)
    {
        bundle.Contributors.AddExternalFiles(files.Select(file => new BundleFile(file, true)).ToArray());
        return bundle;
    }

    public static BundleConfiguration RemoveFiles(this BundleConfiguration bundle, params string[] files)
    {
        bundle.Contributors.RemoveBundleFile(files);
        return bundle;
    }

    public static BundleConfiguration RemoveFiles(this BundleConfiguration bundle, Func<string, bool> predicate)
    {
        bundle.Contributors.RemoveBundleFile(predicate);
        return bundle;
    }

    public static BundleConfiguration AddContributors(
        this BundleConfiguration bundle,
        params IBundleContributor[] contributors)
    {
        Check.NotNull(contributors, nameof(contributors));
        foreach (var contributor in contributors)
        {
            bundle.Contributors.Add(contributor);
        }

        return bundle;
    }

    public static BundleConfiguration AddContributors(this BundleConfiguration bundle, params Type[] contributorTypes)
    {
        Check.NotNull(contributorTypes, nameof(contributorTypes));
        foreach (var contributorType in contributorTypes)
        {
            bundle.Contributors.Add(contributorType);
        }

        return bundle;
    }

    public static BundleConfiguration AddBaseBundles(this BundleConfiguration bundle, params string[] bundleNames)
    {
        Check.NotNull(bundleNames, nameof(bundleNames));
        bundle.BaseBundles.AddRange(bundleNames);
        return bundle;
    }
}
