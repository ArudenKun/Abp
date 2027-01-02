using Hangfire;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireModuleTests
{
    [Fact]
    public void Module_Should_Allow_Null_Server_Factory_And_Resolve_Configured_Storage()
    {
        using var app = AbpApplicationFactory.Create<HangfireLifecycleTestModule>();
        app.Initialize();

        var server = app.ServiceProvider.GetRequiredService<AbpHangfireBackgroundJobServer>();

        Assert.Null(server.HangfireJobServer);
        Assert.Same(
            HangfireLifecycleTestModule.Storage,
            app.ServiceProvider.GetRequiredService<JobStorage>()
        );
        Assert.IsType<AbpHangfireJobActivator>(
            app.ServiceProvider.GetRequiredService<JobActivator>()
        );
    }

    [Fact]
    public void BackgroundJobsModule_Should_Disable_Server_When_JobExecution_Is_Disabled()
    {
        using var app = AbpApplicationFactory.Create<HangfireBackgroundJobsDisabledTestModule>();
        app.Initialize();

        var server = app.ServiceProvider.GetRequiredService<AbpHangfireBackgroundJobServer>();

        Assert.Null(server.HangfireJobServer);
    }

    [Fact]
    public void BackgroundWorkersModule_Should_Disable_Server_When_Workers_Are_Disabled()
    {
        using var app = AbpApplicationFactory.Create<HangfireBackgroundWorkersDisabledTestModule>();
        app.Initialize();

        var server = app.ServiceProvider.GetRequiredService<AbpHangfireBackgroundJobServer>();

        Assert.Null(server.HangfireJobServer);
    }
}

[DependsOn(typeof(AbpBackgroundJobsHangfireModule))]
public class HangfireBackgroundJobsDisabledTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpHangfire(configuration =>
        {
            configuration.UseStorage(HangfireLifecycleTestModule.Storage);
        });
        Configure<AbpBackgroundJobOptions>(options => options.IsJobExecutionEnabled = false);
    }
}

[DependsOn(typeof(AbpBackgroundWorkersHangfireModule))]
public class HangfireBackgroundWorkersDisabledTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpHangfire(configuration =>
        {
            configuration.UseStorage(HangfireLifecycleTestModule.Storage);
        });
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
    }
}

[DependsOn(typeof(AbpHangfireModule))]
public class HangfireLifecycleTestModule : AbpModule
{
    public static StubJobStorage Storage { get; } = new StubJobStorage();

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpHangfire(configuration =>
        {
            configuration.UseStorage(Storage);
        });

        Configure<AbpHangfireOptions>(options =>
        {
            options.BackgroundJobServerFactory = _ => null;
        });
    }
}

public sealed class StubJobStorage : JobStorage
{
    public override IStorageConnection GetConnection()
    {
        throw new System.NotSupportedException();
    }

    public override IMonitoringApi GetMonitoringApi()
    {
        throw new System.NotSupportedException();
    }
}
