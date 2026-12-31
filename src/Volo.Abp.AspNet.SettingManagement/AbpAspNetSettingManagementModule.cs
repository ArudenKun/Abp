using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Application;
using Volo.Abp.Authorization.Permissions;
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
        context.Services.AddTransient<IPermissionDefinitionProvider, SettingManagementPermissionDefinitionProvider>();
        context.Services.TryAddTransient<ISettingManagementStore, SettingManagementStore>();
        context.Services.TryAddTransient<ISettingStore, SettingStore>();
        context.Services.Replace(
            ServiceDescriptor.Transient<IDynamicSettingDefinitionStore, NullDynamicSettingDefinitionStore>()
        );

        Configure<SettingManagementOptions>(options =>
        {
            // Setting definitions stay in code/configuration. Overrides are persisted when edited in the UI/API.
            options.SaveStaticSettingsToDatabase = false;
            options.IsDynamicSettingStoreEnabled = false;
        });
    }
}
