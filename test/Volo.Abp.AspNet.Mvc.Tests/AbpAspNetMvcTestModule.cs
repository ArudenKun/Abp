using System;
using Volo.Abp.AspNet.Imaging;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Mvc.Tests;

[DependsOn(typeof(AbpAspNetMvcModule), typeof(AbpAspNetImagingModule))]
public class AbpAspNetMvcTestModule : AbpModule
{
    /// <summary>
    /// Test only hook executed after all framework modules have configured their services,
    /// allowing tests to replace registrations. Tests run sequentially.
    /// </summary>
    internal static Action<ServiceConfigurationContext>? ConfigureServicesAction { get; set; }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("fr", "fr", "French"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Turkish"));
            options.Languages.Add(new LanguageInfo("zh-Hans", "zh-Hans", "Chinese (Simplified)"));
        });

        ConfigureServicesAction?.Invoke(context);
    }
}
