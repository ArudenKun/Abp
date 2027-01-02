using Volo.Abp.Threading;

namespace StandardSample.EntityFramework;

public static class StandardSampleEfCoreEntityExtensionMappings
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        StandardSampleGlobalFeatureConfigurator.Configure();
        StandardSampleModuleExtensionConfigurator.Configure();

        OneTimeRunner.Run(() =>
        {
            // EF6 stores extra properties in the ExtraPropertiesJson column instead of
            // mapping individual properties with EF Core's MapEfCoreProperty APIs.
        });
    }
}
