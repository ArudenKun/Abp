using Volo.Abp.BackgroundJobs;
using System;
using System.Reflection;
using System.Threading.Tasks;
using Hangfire;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.AspNet.Hangfire;

namespace Volo.Abp.AspNet.BackgroundJobs.Hangfire;

[Dependency(ReplaceServices = true)]
public class HangfireBackgroundJobManager : IBackgroundJobManager, ITransientDependency
{
    protected IOptions<AbpBackgroundJobOptions> BackgroundJobOptions { get; }

    protected IOptions<AbpHangfireOptions> HangfireOptions { get; }

    public HangfireBackgroundJobManager(
        IOptions<AbpBackgroundJobOptions> backgroundJobOptions,
        IOptions<AbpHangfireOptions> hangfireOptions
    )
    {
        BackgroundJobOptions = backgroundJobOptions;
        HangfireOptions = hangfireOptions;
    }

    public virtual Task<string> EnqueueAsync<TArgs>(
        TArgs args,
        BackgroundJobPriority priority = BackgroundJobPriority.Normal,
        TimeSpan? delay = null
    )
    {
        return Task.FromResult(
            delay.HasValue
                ? BackgroundJob.Schedule<HangfireJobExecutionAdapter<TArgs>>(
                    adapter => adapter.ExecuteAsync(GetQueueName(typeof(TArgs)), args, default),
                    delay.Value
                )
                : BackgroundJob.Enqueue<HangfireJobExecutionAdapter<TArgs>>(
                    adapter => adapter.ExecuteAsync(GetQueueName(typeof(TArgs)), args, default)
                )
        );
    }

    protected virtual string GetQueueName(Type argsType)
    {
        var queueAttribute = BackgroundJobOptions
            .Value.GetJob(argsType)
            .JobType.GetCustomAttribute<QueueAttribute>();

        if (queueAttribute == null)
        {
            return HangfireOptions.Value.DefaultQueue;
        }

        return HangfireOptions.Value.DefaultQueuePrefix + queueAttribute.Queue;
    }
}
