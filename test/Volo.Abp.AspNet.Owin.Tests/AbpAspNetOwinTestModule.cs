using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Owin.Tests;

[DependsOn(typeof(AbpAspNetOwinModule), typeof(AbpAspNetCoreSerilogModule))]
public class AbpAspNetOwinTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("fr", "fr", "French"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Turkish"));
            options.Languages.Add(new LanguageInfo("zh-Hans", "zh-Hans", "Chinese (Simplified)"));
        });
    }
}

/// <summary>
/// A module that does not depend on <see cref="AbpAspNetOwinModule"/>.
/// </summary>
public class InvalidOwinStartupModule : AbpModule
{
}
