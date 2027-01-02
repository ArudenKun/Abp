using System;
using System.Data.Common;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.AuditLogging.Tests;

[DisableConventionalRegistration]
public class TestAuditLoggingDbContext : AbpDbContext<TestAuditLoggingDbContext>
{
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    public DbSet<AuditLogAction> AuditLogActions { get; set; } = null!;

    public DbSet<EntityChange> EntityChanges { get; set; } = null!;

    public DbSet<EntityPropertyChange> EntityPropertyChanges { get; set; } = null!;

    public TestAuditLoggingDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureAuditLogging();
    }
}

[DependsOn(typeof(AbpAspNetAuditLoggingModule), typeof(AbpEntityFrameworkModule))]
public class AuditLoggingTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<TestAuditLoggingDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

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

internal static class AuditLoggingTestHelper
{
    public static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<AuditLoggingTestModule>();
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

    public static async Task SaveAuditAsync(
        IAbpApplicationWithInternalServiceProvider app,
        AuditLogInfo auditInfo
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IAuditingStore>();
        await store.SaveAsync(auditInfo);
    }
}
