using System;
using System.Data.Common;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.SettingManagement.Tests;

[DisableConventionalRegistration]
public class TestSettingManagementDbContext : AbpDbContext<TestSettingManagementDbContext>
{
    public DbSet<Setting> Settings { get; set; } = null!;

    public TestSettingManagementDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureSettingManagement();
    }
}

public class ThrowingLocalizableString : ILocalizableString
{
    public LocalizedString Localize(IStringLocalizerFactory stringLocalizerFactory)
    {
        throw new InvalidOperationException("Localization failure.");
    }
}

public class TestSettingDefinitionProvider : SettingDefinitionProvider
{
    public const string Plain = "Test.Plain";
    public const string Localized = "Test.Localized";
    public const string NoDefault = "Test.NoDefault";
    public const string BrokenDisplayName = "Test.BrokenDisplayName";

    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                Plain,
                "default-value",
                isVisibleToClients: true
            )
        );
        context.Add(
            new SettingDefinition(
                Localized,
                "localized-default",
                new FixedLocalizableString("Localized display")
            )
        );
        context.Add(new SettingDefinition(NoDefault));
        context.Add(
            new SettingDefinition(
                BrokenDisplayName,
                "broken-default",
                new ThrowingLocalizableString()
            )
        );
    }
}

[DependsOn(typeof(AbpAspNetSettingManagementModule), typeof(AbpEntityFrameworkModule))]
public class SettingManagementTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddDistributedMemoryCache();
        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<TestSettingManagementDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<
            ISettingRepository,
            EfSettingRepository<TestSettingManagementDbContext>
        >();
        context.Services.AddTransient<
            ISettingDefinitionRecordRepository,
            EfSettingDefinitionRecordRepository<TestSettingManagementDbContext>
        >();

        context.Services.Replace(
            ServiceDescriptor.Singleton<IPermissionChecker, AlwaysAllowPermissionChecker>()
        );
    }
}

internal sealed class AlwaysAllowPermissionChecker : IPermissionChecker
{
    public Task<bool> IsGrantedAsync(string permissionName)
    {
        return Task.FromResult(true);
    }

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? user, string permissionName)
    {
        return Task.FromResult(true);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = PermissionGrantResult.Granted;
        }

        return Task.FromResult(result);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(
        ClaimsPrincipal? user,
        string[] names
    )
    {
        return IsGrantedAsync(names);
    }
}

internal static class SettingManagementTestHelper
{
    public static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<SettingManagementTestModule>();
        app.Initialize();
        return app;
    }

    public static async Task WithUnitOfWorkAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task> action
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin();
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    public static async Task<T> WithUnitOfWorkAsync<T>(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task<T>> action
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin();
        var result = await action(scope.ServiceProvider);
        await uow.CompleteAsync();
        return result;
    }
}
