using Volo.Abp.GlobalFeatures;
using Volo.Abp.Threading;

namespace StandardSample;

public static class StandardSampleGlobalFeatureConfigurator
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        OneTimeRunner.Run(() =>
        {
            // GlobalFeatureManager.Instance.Modules...
        });
    }
}
