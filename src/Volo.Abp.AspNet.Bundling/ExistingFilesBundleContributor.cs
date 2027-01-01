using System.Collections.Generic;

namespace Volo.Abp.AspNet.Bundling;

/// <summary>
/// Adds only files that exist in the current web root. Useful for generated templates where
/// theme/icon assets are pruned at generation time.
/// </summary>
public class ExistingFilesBundleContributor : BundleContributor
{
    public List<string> CandidateFiles { get; }

    public ExistingFilesBundleContributor(params string[] candidateFiles)
    {
        CandidateFiles = new List<string>(candidateFiles ?? new string[0]);
    }

    public override void ConfigureBundle(BundleConfigurationContext context)
    {
        foreach (var file in CandidateFiles)
        {
            if (context.FileProvider.GetFileInfo(file).Exists)
            {
                context.Files.Add(new BundleFile(file));
            }
        }
    }
}
