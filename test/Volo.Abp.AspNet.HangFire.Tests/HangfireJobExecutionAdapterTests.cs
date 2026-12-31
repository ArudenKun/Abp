using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Xunit;
using MicrosoftOptions = Microsoft.Extensions.Options.Options;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class HangfireJobExecutionAdapterTests
{
    public class TestJobArgs
    {
        public string Value { get; set; } = string.Empty;
    }

    [BackgroundJobName("TestJob")]
    public class TestJob : IAsyncBackgroundJob<TestJobArgs>
    {
        public Task ExecuteAsync(TestJobArgs args) => Task.CompletedTask;
    }

    private sealed class RecordingJobExecuter : IBackgroundJobExecuter
    {
        public JobExecutionContext? Context { get; private set; }
        public bool ResolvedScopedService { get; private set; }

        public Task ExecuteAsync(JobExecutionContext context)
        {
            Context = context;
            ResolvedScopedService =
                context.ServiceProvider.GetService<ThrowawayScopedService>() != null;
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowawayScopedService
    {
    }

    [Fact]
    public async Task Should_Execute_Job_Through_BackgroundJobExecuter_In_New_Scope()
    {
        var services = new ServiceCollection();
        services.AddScoped<ThrowawayScopedService>();
        using var serviceProvider = services.BuildServiceProvider();

        var executer = new RecordingJobExecuter();
        var options = new AbpBackgroundJobOptions();
        options.AddJob(typeof(TestJob));

        var adapter = new HangfireJobExecutionAdapter<TestJobArgs>(
            MicrosoftOptions.Create(options),
            executer,
            serviceProvider.GetRequiredService<IServiceScopeFactory>()
        );

        var args = new TestJobArgs { Value = "hello" };
        await adapter.ExecuteAsync("test_queue", args, CancellationToken.None);

        Assert.NotNull(executer.Context);
        Assert.Equal(typeof(TestJob), executer.Context!.JobType);
        Assert.Same(args, executer.Context.JobArgs);
        Assert.Equal(CancellationToken.None, executer.Context.CancellationToken);
        Assert.True(executer.ResolvedScopedService);
    }

    [Fact]
    public async Task Should_Throw_When_Job_Execution_Is_Disabled()
    {
        var services = new ServiceCollection();
        using var serviceProvider = services.BuildServiceProvider();
        var options = new AbpBackgroundJobOptions
        {
            IsJobExecutionEnabled = false
        };

        var adapter = new HangfireJobExecutionAdapter<TestJobArgs>(
            MicrosoftOptions.Create(options),
            new RecordingJobExecuter(),
            serviceProvider.GetRequiredService<IServiceScopeFactory>()
        );

        await Assert.ThrowsAsync<AbpException>(() =>
            adapter.ExecuteAsync("test_queue", new TestJobArgs(), CancellationToken.None)
        );
    }
}
