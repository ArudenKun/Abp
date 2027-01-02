using Volo.Abp.Threading;

namespace TemplateApp.EntityFramework;

public static class TemplatePrefixEfCoreEntityExtensionMappings
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        TemplatePrefixGlobalFeatureConfigurator.Configure();
        TemplatePrefixModuleExtensionConfigurator.Configure();

        OneTimeRunner.Run(() =>
        {
            // EF6 serializes the ExtraProperties dictionary through the ExtraPropertiesJson
            // backing property, mapped to the ExtraProperties database column. Individual
            // extra properties are not mapped with EF Core's MapEfCoreProperty APIs.
        });
    }
}
