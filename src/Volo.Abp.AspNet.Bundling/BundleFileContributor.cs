using System.Collections.Generic;
using System.Linq;

namespace Volo.Abp.AspNet.Bundling;

public class BundleFileContributor : BundleContributor
{
    public List<BundleFile> Files { get; }

    public BundleFileContributor(params BundleFile[] files)
    {
        Files = files?.ToList() ?? new List<BundleFile>();
    }

    public BundleFileContributor(IEnumerable<string> files)
    {
        Files = files?.Select(file => new BundleFile(file)).ToList() ?? new List<BundleFile>();
    }

    public override void ConfigureBundle(BundleConfigurationContext context)
    {
        context.Files.AddRange(Files);
    }
}
