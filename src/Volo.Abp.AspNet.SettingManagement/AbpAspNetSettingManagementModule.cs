using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Application;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace Volo.Abp.SettingManagement;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpSettingManagementDomainModule),
    typeof(AbpDddApplicationModule)
)]
public class AbpAspNetSettingManagementModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Singleton<IDynamicSettingDefinitionStore, NullDynamicSettingDefinitionStore>()
        );

        Configure<SettingManagementOptions>(options =>
        {
            // Setting definitions stay in code/configuration. Overrides are persisted when edited in the UI/API.
            options.SaveStaticSettingsToDatabase = false;
            options.IsDynamicSettingStoreEnabled = false;
        });
    }
}
