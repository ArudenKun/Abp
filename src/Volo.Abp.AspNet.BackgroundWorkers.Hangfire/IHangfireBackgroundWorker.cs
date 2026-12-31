using Volo.Abp.BackgroundWorkers;
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

public interface IHangfireBackgroundWorker : IBackgroundWorker, IRunnable, ISingletonDependency
{
    string? RecurringJobId { get; set; }

    string CronExpression { get; set; }

    TimeZoneInfo? TimeZone { get; set; }

    string? Queue { get; set; }

    Task DoWorkAsync(CancellationToken cancellationToken = default);
}
