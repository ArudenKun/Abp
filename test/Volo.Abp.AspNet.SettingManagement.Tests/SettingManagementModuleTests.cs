using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DynamicProxy;
using Volo.Abp.MultiTenancy;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Xunit;

namespace Volo.Abp.AspNet.SettingManagement.Tests;

public class SettingManagementModuleTests
{
    [Fact]
    public async Task Module_Should_Use_Official_Domain_Services_And_Definition_Persistence()
    {
        using var app = SettingManagementTestHelper.CreateApp();
        var services = app.ServiceProvider;

        Assert.Equal(
            typeof(DynamicSettingDefinitionStore),
            ProxyHelper.GetUnProxiedType(
                services.GetRequiredService<IDynamicSettingDefinitionStore>()
            )
        );
        Assert.Equal(
            typeof(SettingManagementStore),
            ProxyHelper.GetUnProxiedType(
                services.GetRequiredService<ISettingManagementStore>()
            )
        );
        Assert.Equal(
            typeof(EfSettingRepository<TestSettingManagementDbContext>),
            ProxyHelper.GetUnProxiedType(services.GetRequiredService<ISettingRepository>())
        );
        Assert.Equal(
            typeof(SettingManager),
            ProxyHelper.GetUnProxiedType(services.GetRequiredService<ISettingManager>())
        );
        Assert.Equal(
            typeof(SettingAppService),
            ProxyHelper.GetUnProxiedType(services.GetRequiredService<ISettingAppService>())
        );

        var options = services.GetRequiredService<IOptions<SettingManagementOptions>>().Value;
        Assert.True(options.SaveStaticSettingsToDatabase);
        Assert.False(options.IsDynamicSettingStoreEnabled);

        var permissionManager = services.GetRequiredService<IPermissionDefinitionManager>();
        var groups = await permissionManager.GetGroupsAsync();
        var group = Assert.Single(
            groups,
            item => item.Name == SettingManagementPermissions.GroupName
        );
        var permission = Assert.Single(
            group.Permissions,
            item => item.Name == SettingManagementPermissions.Settings
        );
        Assert.Equal(MultiTenancySides.Both, permission.MultiTenancySide);
    }

    [Fact]
    public void SettingAppService_Should_Require_Setting_Management_Permission()
    {
        var attribute = typeof(SettingAppService).GetCustomAttribute<AuthorizeAttribute>(
            inherit: true
        );

        Assert.NotNull(attribute);
        Assert.Equal(SettingManagementPermissions.Settings, attribute!.Policy);
    }
}
