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
            // EF6 stores extra properties in the ExtraPropertiesJson column instead of
            // mapping individual properties with EF Core's MapEfCoreProperty APIs.
        });
    }
}
