using Volo.Abp.BackgroundWorkers;
using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Hangfire;
using Hangfire.Common;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DynamicProxy;
using Volo.Abp.AspNet.Hangfire;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IBackgroundWorkerManager), typeof(HangfireBackgroundWorkerManager))]
public class HangfireBackgroundWorkerManager : BackgroundWorkerManager, ISingletonDependency
{
    private static readonly MethodInfo? GetRecurringJobIdMethodInfo = typeof(RecurringJob).GetMethod(
        "GetRecurringJobId",
        BindingFlags.Static | BindingFlags.NonPublic
    );

    protected AbpHangfireBackgroundJobServer? BackgroundJobServer { get; set; }

    protected IServiceProvider ServiceProvider { get; }

    public HangfireBackgroundWorkerManager(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public void Initialize()
    {
        BackgroundJobServer = ServiceProvider.GetRequiredService<AbpHangfireBackgroundJobServer>();
    }

    public override async Task AddAsync(
        IBackgroundWorker worker,
        CancellationToken cancellationToken = default
    )
    {
        var logger = ServiceProvider.GetRequiredService<ILogger<HangfireBackgroundWorkerManager>>();
        var hangfireOptions = ServiceProvider.GetRequiredService<IOptions<AbpHangfireOptions>>().Value;
        var defaultQueuePrefix = hangfireOptions.DefaultQueuePrefix;
        var defaultQueue = hangfireOptions.DefaultQueue;

        if (worker is IHangfireBackgroundWorker hangfireBackgroundWorker)
        {
            var unProxyWorker = ProxyHelper.UnProxy(hangfireBackgroundWorker);
            var queue = string.IsNullOrWhiteSpace(hangfireBackgroundWorker.Queue)
                ? defaultQueue
                : defaultQueuePrefix + hangfireBackgroundWorker.Queue;

            Expression<Func<Task>> methodCall = () =>
                ((IHangfireBackgroundWorker)unProxyWorker).DoWorkAsync(cancellationToken);

            if (!JobStorage.Current.HasFeature(JobStorageFeatures.JobQueueProperty))
            {
                logger.LogError(
                    "Current storage doesn't support specifying queues({Queue}) directly for a specific job. Please use the QueueAttribute instead.",
                    queue
                );

                RecurringJob.AddOrUpdate(
                    hangfireBackgroundWorker.RecurringJobId,
                    methodCall,
                    hangfireBackgroundWorker.CronExpression,
                    new RecurringJobOptions { TimeZone = hangfireBackgroundWorker.TimeZone }
                );
            }
            else
            {
                RecurringJob.AddOrUpdate(
                    hangfireBackgroundWorker.RecurringJobId,
                    queue!,
                    methodCall,
                    hangfireBackgroundWorker.CronExpression,
                    new RecurringJobOptions { TimeZone = hangfireBackgroundWorker.TimeZone }
                );
            }

            return;
        }

        if (worker is AsyncPeriodicBackgroundWorkerBase || worker is PeriodicBackgroundWorkerBase)
        {
            int? period = null;
            string? cronExpression = null;

            if (worker is AsyncPeriodicBackgroundWorkerBase asyncPeriodicWorker)
            {
                period = asyncPeriodicWorker.Period;
                cronExpression = asyncPeriodicWorker.CronExpression;
            }
            else if (worker is PeriodicBackgroundWorkerBase periodicWorker)
            {
                period = periodicWorker.Period;
                cronExpression = periodicWorker.CronExpression;
            }

            if (!period.HasValue && string.IsNullOrWhiteSpace(cronExpression))
            {
                logger.LogError(
                    "Cannot add periodic background worker {WorkerType} to Hangfire scheduler, because both Period and CronExpression are not set. You can either set Period or CronExpression property of the worker.",
                    worker.GetType().FullName
                );
                return;
            }

            var workerAdapter = (IHangfireBackgroundWorker)ServiceProvider.GetRequiredService(
                typeof(HangfirePeriodicBackgroundWorkerAdapter<>).MakeGenericType(
                    ProxyHelper.GetUnProxiedType(worker)
                )
            );

            Expression<Func<Task>> methodCall = () => workerAdapter.DoWorkAsync(cancellationToken);
            var recurringJobId = string.IsNullOrWhiteSpace(workerAdapter.RecurringJobId)
                ? GetRecurringJobId(worker, methodCall)
                : workerAdapter.RecurringJobId;
            var queue = string.IsNullOrWhiteSpace(workerAdapter.Queue)
                ? defaultQueue
                : defaultQueuePrefix + workerAdapter.Queue;

            if (!JobStorage.Current.HasFeature(JobStorageFeatures.JobQueueProperty))
            {
                logger.LogError(
                    "Current storage doesn't support specifying queues({Queue}) directly for a specific job. Please use the QueueAttribute instead.",
                    queue
                );

                RecurringJob.AddOrUpdate(
                    recurringJobId,
                    methodCall,
                    cronExpression ?? GetCron(period!.Value),
                    new RecurringJobOptions { TimeZone = workerAdapter.TimeZone }
                );
            }
            else
            {
                RecurringJob.AddOrUpdate(
                    recurringJobId,
                    queue!,
                    methodCall,
                    cronExpression ?? GetCron(period!.Value),
                    new RecurringJobOptions { TimeZone = workerAdapter.TimeZone }
                );
            }

            return;
        }

        await base.AddAsync(worker, cancellationToken).ConfigureAwait(false);
    }

    protected virtual string? GetRecurringJobId(
        IBackgroundWorker worker,
        Expression<Func<Task>> methodCall
    )
    {
        string? recurringJobId = null;
        if (GetRecurringJobIdMethodInfo != null)
        {
            var job = Job.FromExpression(methodCall);
            recurringJobId = (string?)GetRecurringJobIdMethodInfo.Invoke(null, new object[] { job });
        }

        if (string.IsNullOrWhiteSpace(recurringJobId))
        {
            recurringJobId =
                "HangfirePeriodicBackgroundWorkerAdapter<" + worker.GetType().Name + ">.DoWorkAsync";
        }

        return recurringJobId;
    }

    protected virtual string GetCron(int period)
    {
        var timeSpan = TimeSpan.FromMilliseconds(period);

        if (timeSpan.TotalSeconds <= 59)
        {
            var seconds = Math.Max(1, (int)Math.Round(timeSpan.TotalSeconds));
            return $"*/{seconds} * * * * *";
        }

        if (timeSpan.TotalMinutes <= 59)
        {
            var minutes = Math.Max(1, (int)Math.Round(timeSpan.TotalMinutes));
            return $"*/{minutes} * * * *";
        }

        if (timeSpan.TotalHours <= 23)
        {
            var hours = Math.Max(1, (int)Math.Round(timeSpan.TotalHours));
            return $"0 */{hours} * * *";
        }

        if (timeSpan.TotalDays <= 31)
        {
            var days = Math.Max(1, (int)Math.Round(timeSpan.TotalDays));
            return $"0 0 0 1/{days} * *";
        }

        throw new AbpException(
            $"Cannot convert period: {period} to cron expression, use HangfireBackgroundWorkerBase to define worker"
        );
    }
}
