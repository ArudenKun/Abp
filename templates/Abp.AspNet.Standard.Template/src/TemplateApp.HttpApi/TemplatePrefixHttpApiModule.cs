using Localization.Resources.AbpUi;
using TemplateApp.Localization;
using Volo.Abp.AspNet.WebApi;
using Volo.Abp.AuditLogging;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace TemplateApp;

[DependsOn(
    typeof(AbpAspNetWebApiModule),
    typeof(TemplatePrefixApplicationModule),
    typeof(TemplatePrefixApplicationContractsModule)
)]
public class TemplatePrefixHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ConfigureLocalization();

        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(TemplatePrefixApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(IdentityUserAppService).Assembly);
            options.ConventionalControllers.Create(typeof(PermissionAppService).Assembly);
            options.ConventionalControllers.Create(typeof(AuditLogAppService).Assembly);
            options.ConventionalControllers.Create(typeof(SettingAppService).Assembly);
            options.ConventionalControllers.Create(typeof(FeatureAppService).Assembly);
            options.ConventionalControllers.Create(typeof(TenantAppService).Assembly);
        });
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<TemplatePrefixResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });
    }
}
