using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.SettingManagement;
using Xunit;

namespace Volo.Abp.AspNet.SettingManagement.Tests;

public class SettingManagementStoreTests
{
    [Fact]
    public async Task Store_Should_Set_Get_List_Update_And_Delete_With_Cache_Invalidation()
    {
        using var app = SettingManagementTestHelper.CreateApp();

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            await store.SetAsync(
                TestSettingDefinitionProvider.Plain,
                "global-1",
                SettingAppService.GlobalProviderName,
                null!
            );
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            Assert.Equal(
                "global-1",
                await store.GetOrNullAsync(
                    TestSettingDefinitionProvider.Plain,
                    SettingAppService.GlobalProviderName,
                    null!
                )
            );
            var values = await store.GetListAsync(
                SettingAppService.GlobalProviderName,
                null!
            );
            var value = Assert.Single(values);
            Assert.Equal(TestSettingDefinitionProvider.Plain, value.Name);
            Assert.Equal("global-1", value.Value);
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            await store.SetAsync(
                TestSettingDefinitionProvider.Plain,
                "global-2",
                SettingAppService.GlobalProviderName,
                null!
            );
            Assert.Equal(
                "global-2",
                await store.GetOrNullAsync(
                    TestSettingDefinitionProvider.Plain,
                    SettingAppService.GlobalProviderName,
                    null!
                )
            );

            var repository = services.GetRequiredService<ISettingRepository>();
            var settings = await repository.GetListAsync(
                SettingAppService.GlobalProviderName,
                null!
            );
            var stored = Assert.Single(settings);
            Assert.Equal("global-2", stored.Value);
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            await store.SetAsync(
                TestSettingDefinitionProvider.Localized,
                "user-value",
                SettingAppService.UserProviderName,
                "user-1"
            );
            await store.SetAsync(
                TestSettingDefinitionProvider.Plain,
                "tenant-value",
                SettingAppService.TenantProviderName,
                "tenant-1"
            );
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            var userValues = await store.GetListAsync(
                SettingAppService.UserProviderName,
                "user-1"
            );
            var userValue = Assert.Single(userValues);
            Assert.Equal(TestSettingDefinitionProvider.Localized, userValue.Name);
            Assert.Equal("user-value", userValue.Value);

            var selected = await store.GetListAsync(
                new[]
                {
                    TestSettingDefinitionProvider.Plain,
                    TestSettingDefinitionProvider.Localized
                },
                SettingAppService.UserProviderName,
                "user-1"
            );
            Assert.Contains(
                selected,
                value =>
                    value.Name == TestSettingDefinitionProvider.Localized &&
                    value.Value == "user-value"
            );
            Assert.Contains(
                selected,
                value =>
                    value.Name == TestSettingDefinitionProvider.Plain &&
                    value.Value == null
            );

            Assert.Equal(
                "tenant-value",
                await store.GetOrNullAsync(
                    TestSettingDefinitionProvider.Plain,
                    SettingAppService.TenantProviderName,
                    "tenant-1"
                )
            );
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            await store.DeleteAsync(
                TestSettingDefinitionProvider.Plain,
                SettingAppService.GlobalProviderName,
                null!
            );
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<ISettingManagementStore>();
            Assert.Null(
                await store.GetOrNullAsync(
                    TestSettingDefinitionProvider.Plain,
                    SettingAppService.GlobalProviderName,
                    null!
                )
            );
            Assert.Empty(
                await store.GetListAsync(SettingAppService.GlobalProviderName, null!)
            );
        });
    }
}
