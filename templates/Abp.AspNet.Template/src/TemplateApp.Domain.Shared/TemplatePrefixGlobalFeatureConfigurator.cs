using Volo.Abp.GlobalFeatures;
using Volo.Abp.Threading;

namespace TemplateApp;

public static class TemplatePrefixGlobalFeatureConfigurator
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
