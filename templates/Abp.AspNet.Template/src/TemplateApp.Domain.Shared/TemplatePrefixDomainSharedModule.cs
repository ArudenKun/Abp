using TemplateApp.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;

namespace TemplateApp;

[DependsOn(typeof(AbpVirtualFileSystemModule))]
public class TemplatePrefixDomainSharedModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        TemplatePrefixGlobalFeatureConfigurator.Configure();
        TemplatePrefixModuleExtensionConfigurator.Configure();
        TemplatePrefixDtoExtensions.Configure();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<TemplatePrefixDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<TemplatePrefixResource>("en")
                .AddBaseTypes(typeof(AbpValidationResource))
                .AddVirtualJson("/Localization/TemplatePrefix");

            options.DefaultResourceType = typeof(TemplatePrefixResource);
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });
    }
}
