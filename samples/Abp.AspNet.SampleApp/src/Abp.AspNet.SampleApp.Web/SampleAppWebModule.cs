using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpAspNetMvcModule),
    typeof(AbpAspNetSignalRModule),
    typeof(SampleAppHttpApiModule),
    typeof(SampleAppEntityFramework6Module),
    typeof(SampleAppApplicationModule),
    typeof(SampleAppDomainModule),
    typeof(SampleAppDomainSharedModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppWebModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("fr", "fr", "Français"));
        });

        Configure<AbpAspNetMvcOptions>(options =>
        {
            options.ApplicationName = "SampleApp";
        });

        context.Services.AddTransient<ISettingDefinitionProvider, SampleAppSettingDefinitionProvider>();
    }
}
