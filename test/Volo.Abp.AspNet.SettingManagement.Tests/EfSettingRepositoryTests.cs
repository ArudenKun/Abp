using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.SettingManagement;
using Xunit;

namespace Volo.Abp.AspNet.SettingManagement.Tests;

public class EfSettingRepositoryTests
{
    [Fact]
    public async Task Repository_Should_Find_And_Filter_Settings_By_Provider_Key_And_Names()
    {
        using var app = SettingManagementTestHelper.CreateApp();

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<ISettingRepository>();
            await repository.InsertAsync(
                new Setting(Guid.NewGuid(), TestSettingDefinitionProvider.Plain, "global", "G", null!)
            );
            await repository.InsertAsync(
                new Setting(
                    Guid.NewGuid(),
                    TestSettingDefinitionProvider.Plain,
                    "user-1-plain",
                    "U",
                    "user-1"
                )
            );
            await repository.InsertAsync(
                new Setting(
                    Guid.NewGuid(),
                    TestSettingDefinitionProvider.Localized,
                    "user-1-localized",
                    "U",
                    "user-1"
                )
            );
            await repository.InsertAsync(
                new Setting(
                    Guid.NewGuid(),
                    TestSettingDefinitionProvider.Plain,
                    "user-2-plain",
                    "U",
                    "user-2"
                )
            );
            await repository.InsertAsync(
                new Setting(
                    Guid.NewGuid(),
                    TestSettingDefinitionProvider.Plain,
                    "tenant-1-plain",
                    "T",
                    "tenant-1"
                )
            );
        });

        await SettingManagementTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<ISettingRepository>();

            var global = await repository.FindAsync(
                TestSettingDefinitionProvider.Plain,
                "G",
                null!
            );
            Assert.NotNull(global);
            Assert.Equal("global", global.Value);

            var found = await repository.FindAsync(
                TestSettingDefinitionProvider.Plain,
                "U",
                "user-1"
            );
            Assert.NotNull(found);
            Assert.Equal("user-1-plain", found.Value);

            Assert.Null(
                await repository.FindAsync(
                    TestSettingDefinitionProvider.Plain,
                    "U",
                    "missing"
                )
            );

            var userOne = await repository.GetListAsync("U", "user-1");
            Assert.Equal(2, userOne.Count);
            Assert.Contains(userOne, setting => setting.Name == TestSettingDefinitionProvider.Plain);
            Assert.Contains(
                userOne,
                setting => setting.Name == TestSettingDefinitionProvider.Localized
            );

            var userTwo = Assert.Single(await repository.GetListAsync("U", "user-2"));
            Assert.Equal("user-2-plain", userTwo.Value);

            var tenant = Assert.Single(await repository.GetListAsync("T", "tenant-1"));
            Assert.Equal("tenant-1-plain", tenant.Value);

            var selected = await repository.GetListAsync(
                new[]
                {
                    TestSettingDefinitionProvider.Plain,
                    TestSettingDefinitionProvider.NoDefault
                },
                "U",
                "user-1"
            );
            var selectedSetting = Assert.Single(selected);
            Assert.Equal(TestSettingDefinitionProvider.Plain, selectedSetting.Name);
            Assert.Equal("user-1-plain", selectedSetting.Value);

            Assert.Empty(await repository.GetListAsync("U", "missing"));
        });
    }
}
