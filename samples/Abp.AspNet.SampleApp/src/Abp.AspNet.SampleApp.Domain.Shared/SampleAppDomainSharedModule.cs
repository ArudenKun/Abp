using Abp.AspNet.SampleApp.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;

namespace Abp.AspNet.SampleApp;

[DependsOn(typeof(AbpVirtualFileSystemModule))]
public class SampleAppDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SampleAppDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<SampleAppResource>("en")
                .AddBaseTypes(typeof(AbpValidationResource))
                .AddVirtualJson("/Localization/SampleApp");

            options.DefaultResourceType = typeof(SampleAppResource);
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });
    }
}
