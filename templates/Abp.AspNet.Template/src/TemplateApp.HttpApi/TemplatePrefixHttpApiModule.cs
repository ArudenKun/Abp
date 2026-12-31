using Volo.Abp.AspNet.WebApi;
using Volo.Abp.AuditLogging;
using Volo.Abp.SettingManagement;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;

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
        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(TemplatePrefixApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(IdentityUserAppService).Assembly);
            options.ConventionalControllers.Create(typeof(PermissionAppService).Assembly);
            options.ConventionalControllers.Create(typeof(AuditLogAppService).Assembly);
            options.ConventionalControllers.Create(typeof(SettingAppService).Assembly);
        });
    }
}
