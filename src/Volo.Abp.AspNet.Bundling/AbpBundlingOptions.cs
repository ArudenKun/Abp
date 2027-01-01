using System.Collections.Generic;

namespace Volo.Abp.AspNet.Bundling;

public class AbpBundlingOptions
{
    public BundleConfigurationCollection StyleBundles { get; }

    public BundleConfigurationCollection ScriptBundles { get; }

    public HashSet<string> MinificationIgnoredFiles { get; }

    /// <summary>
    /// Default: "__bundles".
    /// </summary>
    public string BundleFolderName { get; set; } = "__bundles";

    /// <summary>
    /// Default: Auto.
    /// </summary>
    public BundlingMode Mode { get; set; } = BundlingMode.Auto;

    /// <summary>
    /// Watches local source files and invalidates cached bundles when they change.
    /// Default: true.
    /// </summary>
    public bool WatchSourceFiles { get; set; } = true;

    public bool DeferScriptsByDefault { get; set; }

    public List<string> DeferScripts { get; }

    public bool PreloadStylesByDefault { get; set; }

    public List<string> PreloadStyles { get; }

    public AbpBundlingGlobalAssetsOptions GlobalAssets { get; set; }

    public BundleParameterDictionary Parameters { get; set; }

    public AbpBundlingOptions()
    {
        StyleBundles = new BundleConfigurationCollection();
        ScriptBundles = new BundleConfigurationCollection();
        MinificationIgnoredFiles = new HashSet<string>();
        DeferScripts = new List<string>();
        PreloadStyles = new List<string>();
        GlobalAssets = new AbpBundlingGlobalAssetsOptions();
        Parameters = new BundleParameterDictionary();
    }
}
