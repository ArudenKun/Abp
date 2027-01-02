using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DynamicProxy;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Volo.Abp.AspNet.AuditLogging.Tests;

public class AuditLoggingModuleTests
{
    [Fact]
    public async Task Module_Should_Register_Store_AppService_And_Permission()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var services = app.ServiceProvider;

        Assert.IsType<AbpAuditingStore>(services.GetRequiredService<IAuditingStore>());
        Assert.Equal(
            typeof(AuditLogAppService),
            ProxyHelper.GetUnProxiedType(services.GetRequiredService<IAuditLogAppService>())
        );

        var permissionManager = services.GetRequiredService<IPermissionDefinitionManager>();
        var groups = await permissionManager.GetGroupsAsync();
        var group = Assert.Single(
            groups,
            item => item.Name == AuditLoggingPermissions.GroupName
        );
        var permission = Assert.Single(
            group.Permissions,
            item => item.Name == AuditLoggingPermissions.AuditLogs
        );
        Assert.Equal(MultiTenancySides.Both, permission.MultiTenancySide);
    }

    [Fact]
    public void AuditLogAppService_Should_Require_AuditLogging_Permission()
    {
        var attribute = typeof(AuditLogAppService).GetCustomAttribute<AuthorizeAttribute>(
            inherit: true
        );

        Assert.NotNull(attribute);
        Assert.Equal(AuditLoggingPermissions.AuditLogs, attribute!.Policy);
    }
}
