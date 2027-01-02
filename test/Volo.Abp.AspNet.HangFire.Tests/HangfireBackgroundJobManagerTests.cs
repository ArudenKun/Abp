using System;
using System.Threading.Tasks;
using Hangfire;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.DependencyInjection;
using Xunit;
using MicrosoftOptions = Microsoft.Extensions.Options.Options;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class HangfireBackgroundJobManagerTests
{
    [BackgroundJobName("QueueJob")]
    public class QueueJobArgs
    {
    }

    [Queue("reports")]
    public class QueueJob : IAsyncBackgroundJob<QueueJobArgs>
    {
        public Task ExecuteAsync(QueueJobArgs args) => Task.CompletedTask;
    }

    [BackgroundJobName("DefaultQueueJob")]
    public class DefaultQueueJobArgs
    {
    }

    public class DefaultQueueJob : IAsyncBackgroundJob<DefaultQueueJobArgs>
    {
        public Task ExecuteAsync(DefaultQueueJobArgs args) => Task.CompletedTask;
    }

    [DisableConventionalRegistration]
    private sealed class TestManager : HangfireBackgroundJobManager
    {
        public TestManager(
            IOptions<AbpBackgroundJobOptions> backgroundJobOptions,
            IOptions<AbpHangfireOptions> hangfireOptions
        )
            : base(backgroundJobOptions, hangfireOptions)
        {
        }

        public string QueueName(Type argsType) => GetQueueName(argsType);
    }

    [Fact]
    public void Should_Resolve_Queue_Name_From_Queue_Attribute_And_Default_Prefix()
    {
        var backgroundJobOptions = new AbpBackgroundJobOptions();
        backgroundJobOptions.AddJob(typeof(QueueJob));
        backgroundJobOptions.AddJob(typeof(DefaultQueueJob));

        var manager = new TestManager(
            MicrosoftOptions.Create(backgroundJobOptions),
            MicrosoftOptions.Create(
                new AbpHangfireOptions
                {
                    DefaultQueuePrefix = "sample_",
                    DefaultQueue = "sample_default"
                }
            )
        );

        Assert.Equal("sample_reports", manager.QueueName(typeof(QueueJobArgs)));
        Assert.Equal("sample_default", manager.QueueName(typeof(DefaultQueueJobArgs)));
    }
}
