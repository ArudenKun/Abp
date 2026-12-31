using Volo.Abp.BackgroundWorkers;
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

public abstract class HangfireBackgroundWorkerBase
    : BackgroundWorkerBase,
        IHangfireBackgroundWorker,
        IBackgroundWorker,
        IRunnable,
        ISingletonDependency
{
    public string? RecurringJobId { get; set; }

    public string CronExpression { get; set; } = string.Empty;

    public TimeZoneInfo? TimeZone { get; set; } = TimeZoneInfo.Utc;

    public string? Queue { get; set; }

    public abstract Task DoWorkAsync(CancellationToken cancellationToken = default);
}
