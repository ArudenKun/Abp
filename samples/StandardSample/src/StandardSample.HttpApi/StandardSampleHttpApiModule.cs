using Localization.Resources.AbpUi;
using StandardSample.Localization;
using Volo.Abp.AspNet.WebApi;
using Volo.Abp.AuditLogging;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace StandardSample;

[DependsOn(
    typeof(AbpAspNetWebApiModule),
    typeof(StandardSampleApplicationModule),
    typeof(StandardSampleApplicationContractsModule)
)]
public class StandardSampleHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ConfigureLocalization();

        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(StandardSampleApplicationModule).Assembly);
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
                .Get<StandardSampleResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });
    }
}
