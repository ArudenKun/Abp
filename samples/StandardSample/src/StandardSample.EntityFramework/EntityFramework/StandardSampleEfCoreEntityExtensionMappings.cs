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
            // EF6 serializes the ExtraProperties dictionary through the ExtraPropertiesJson
            // backing property, mapped to the ExtraProperties database column. Individual
            // extra properties are not mapped with EF Core's MapEfCoreProperty APIs.
        });
    }
}
