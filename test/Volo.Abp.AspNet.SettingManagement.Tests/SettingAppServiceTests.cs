using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Xunit;

namespace Volo.Abp.AspNet.SettingManagement.Tests;

public class SettingAppServiceTests
{
    [Fact]
    public async Task GetListAsync_Should_Return_Sorted_Definitions_Defaults_And_Display_Names()
    {
        using var app = SettingManagementTestHelper.CreateApp();

        var items = await GetAllAsync(app, SettingAppService.GlobalProviderName, null);

        var names = items.Select(item => item.Name).ToList();
        Assert.Equal(
            names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList(),
            names
        );

        var plain = Assert.Single(
            items,
            item => item.Name == TestSettingDefinitionProvider.Plain
        );
        Assert.Equal("default-value", plain.DefaultValue);
        Assert.Equal("default-value", plain.Value);
        Assert.False(plain.IsOverridden);
        Assert.Equal(TestSettingDefinitionProvider.Plain, plain.DisplayName);

        var localized = Assert.Single(
            items,
            item => item.Name == TestSettingDefinitionProvider.Localized
        );
        Assert.Equal("localized-default", localized.DefaultValue);
        Assert.Equal("localized-default", localized.Value);
        Assert.Equal("Localized display", localized.DisplayName);

        var noDefault = Assert.Single(
            items,
            item => item.Name == TestSettingDefinitionProvider.NoDefault
        );
        Assert.Equal(string.Empty, noDefault.DefaultValue);
        Assert.Equal(string.Empty, noDefault.Value);

        var brokenDisplayName = Assert.Single(
            items,
            item => item.Name == TestSettingDefinitionProvider.BrokenDisplayName
        );
        Assert.Equal(TestSettingDefinitionProvider.BrokenDisplayName, brokenDisplayName.DisplayName);
        Assert.Equal("broken-default", brokenDisplayName.Value);
    }

    [Fact]
    public async Task Global_Overrides_Should_Update_Provider_And_Be_Deletable()
    {
        using var app = SettingManagementTestHelper.CreateApp();
        var beforeProviderValue = await GetProviderValueAsync(
            app,
            TestSettingDefinitionProvider.Plain
        );
        Assert.Equal("default-value", beforeProviderValue);

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();
            await service.UpdateAsync(
                new UpdateSettingDto
                {
                    Name = TestSettingDefinitionProvider.Plain,
                    Value = "global-override",
                    ProviderName = " g ",
                    ProviderKey = "ignored-for-global"
                }
            );
        });

        var updatedItems = await GetAllAsync(app, "g", null);
        var updated = Assert.Single(
            updatedItems,
            item => item.Name == TestSettingDefinitionProvider.Plain
        );
        Assert.Equal("default-value", updated.DefaultValue);
        Assert.Equal("global-override", updated.Value);
        Assert.True(updated.IsOverridden);
        Assert.Equal(
            "global-override",
            await GetProviderValueAsync(app, TestSettingDefinitionProvider.Plain)
        );

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();
            await service.UpdateAsync(
                new UpdateSettingDto
                {
                    Name = TestSettingDefinitionProvider.NoDefault,
                    Value = "now-set",
                    ProviderName = SettingAppService.GlobalProviderName
                }
            );
        });

        var noDefault = Assert.Single(
            await GetAllAsync(app, SettingAppService.GlobalProviderName, null),
            item => item.Name == TestSettingDefinitionProvider.NoDefault
        );
        Assert.Equal("now-set", noDefault.Value);
        Assert.True(noDefault.IsOverridden);

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();
            await service.DeleteAsync(
                new DeleteSettingDto
                {
                    Name = TestSettingDefinitionProvider.Plain,
                    ProviderName = SettingAppService.GlobalProviderName
                }
            );
            await service.DeleteAsync(
                new DeleteSettingDto
                {
                    Name = TestSettingDefinitionProvider.NoDefault,
                    ProviderName = "g"
                }
            );
        });

        var resetItems = await GetAllAsync(app, SettingAppService.GlobalProviderName, null);
        var reset = Assert.Single(
            resetItems,
            item => item.Name == TestSettingDefinitionProvider.Plain
        );
        Assert.Equal("default-value", reset.Value);
        Assert.False(reset.IsOverridden);
        Assert.Equal(
            "default-value",
            await GetProviderValueAsync(app, TestSettingDefinitionProvider.Plain)
        );
    }

    [Fact]
    public async Task User_And_Tenant_Overrides_Should_Normalize_Provider_Values()
    {
        using var app = SettingManagementTestHelper.CreateApp();

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();
            await service.UpdateAsync(
                new UpdateSettingDto
                {
                    Name = TestSettingDefinitionProvider.Plain,
                    Value = "user-first",
                    ProviderName = " u ",
                    ProviderKey = " user-1 "
                }
            );
            await service.UpdateAsync(
                new UpdateSettingDto
                {
                    Name = TestSettingDefinitionProvider.Plain,
                    Value = "user-second",
                    ProviderName = "U",
                    ProviderKey = "user-1"
                }
            );
            await service.UpdateAsync(
                new UpdateSettingDto
                {
                    Name = TestSettingDefinitionProvider.Localized,
                    Value = "tenant-value",
                    ProviderName = " t ",
                    ProviderKey = " tenant-1 "
                }
            );
        });

        var userItems = await GetAllAsync(app, "u", " user-1 ");
        var userSetting = Assert.Single(
            userItems,
            item => item.Name == TestSettingDefinitionProvider.Plain
        );
        Assert.Equal("user-second", userSetting.Value);
        Assert.True(userSetting.IsOverridden);

        var tenantItems = await GetAllAsync(app, "T", "tenant-1");
        var tenantSetting = Assert.Single(
            tenantItems,
            item => item.Name == TestSettingDefinitionProvider.Localized
        );
        Assert.Equal("tenant-value", tenantSetting.Value);
        Assert.True(tenantSetting.IsOverridden);

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();
            await service.DeleteAsync(
                new DeleteSettingDto
                {
                    Name = TestSettingDefinitionProvider.Plain,
                    ProviderName = "u",
                    ProviderKey = " user-1 "
                }
            );
            await service.DeleteAsync(
                new DeleteSettingDto
                {
                    Name = TestSettingDefinitionProvider.Localized,
                    ProviderName = "t",
                    ProviderKey = "tenant-1"
                }
            );
        });

        var userAfterDelete = Assert.Single(
            await GetAllAsync(app, SettingAppService.UserProviderName, "user-1"),
            item => item.Name == TestSettingDefinitionProvider.Plain
        );
        Assert.False(userAfterDelete.IsOverridden);
        Assert.Equal("default-value", userAfterDelete.Value);

        var tenantAfterDelete = Assert.Single(
            await GetAllAsync(app, SettingAppService.TenantProviderName, "tenant-1"),
            item => item.Name == TestSettingDefinitionProvider.Localized
        );
        Assert.False(tenantAfterDelete.IsOverridden);
        Assert.Equal("localized-default", tenantAfterDelete.Value);
    }

    [Fact]
    public async Task Operations_Should_Validate_Provider_Key_And_Setting_Name()
    {
        using var app = SettingManagementTestHelper.CreateApp();

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var service = services.GetRequiredService<ISettingAppService>();

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync(" ", null)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync("X", null)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync(SettingAppService.UserProviderName, null)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync(SettingAppService.UserProviderName, " ")
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync(SettingAppService.TenantProviderName, null)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetListAsync(SettingAppService.TenantProviderName, "")
            );

            var directService = new SettingAppService(
                services.GetRequiredService<ISettingDefinitionManager>(),
                services.GetRequiredService<ISettingManagementStore>()
            );
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                directService.UpdateAsync(null!)
            );
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                directService.DeleteAsync(null!)
            );

            await Assert.ThrowsAsync<Volo.Abp.AbpException>(() =>
                service.UpdateAsync(
                    new UpdateSettingDto
                    {
                        Name = "Test.Missing",
                        Value = "value",
                        ProviderName = SettingAppService.GlobalProviderName
                    }
                )
            );
            await Assert.ThrowsAsync<Volo.Abp.AbpException>(() =>
                service.DeleteAsync(
                    new DeleteSettingDto
                    {
                        Name = "Test.Missing",
                        ProviderName = SettingAppService.GlobalProviderName
                    }
                )
            );
        });
    }

    private static Task<List<SettingItemDto>> GetAllAsync(
        IAbpApplicationWithInternalServiceProvider app,
        string providerName,
        string? providerKey
    )
    {
        return SettingManagementTestHelper.WithUnitOfWorkAsync(
            app,
            services =>
                services
                    .GetRequiredService<ISettingAppService>()
                    .GetListAsync(providerName, providerKey)
        );
    }

    private static Task<string?> GetProviderValueAsync(
        IAbpApplicationWithInternalServiceProvider app,
        string name
    )
    {
        return SettingManagementTestHelper.WithUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<ISettingProvider>().GetOrNullAsync(name)
        );
    }
}
