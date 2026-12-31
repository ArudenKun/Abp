using Volo.Abp.BackgroundWorkers;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

public class HangfirePeriodicBackgroundWorkerAdapter<TWorker> : HangfireBackgroundWorkerBase
    where TWorker : IBackgroundWorker
{
    private readonly MethodInfo? _doWorkAsyncMethod;
    private readonly MethodInfo? _doWorkMethod;

    public HangfirePeriodicBackgroundWorkerAdapter(
        IOptions<AbpHangfirePeriodicBackgroundWorkerAdapterOptions> options
    )
    {
        TimeZone = options.Value.TimeZone;
        Queue = options.Value.Queue;
        RecurringJobId = BackgroundWorkerNameAttribute.GetNameOrNull<TWorker>();
        _doWorkAsyncMethod = typeof(TWorker).GetMethod(
            "DoWorkAsync",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        _doWorkMethod = typeof(TWorker).GetMethod(
            "DoWork",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
    }

    public override async Task DoWorkAsync(CancellationToken cancellationToken = default)
    {
        var workerContext = new PeriodicBackgroundWorkerContext(ServiceProvider, cancellationToken);
        var worker = ServiceProvider.GetRequiredService<TWorker>();

        if (worker is AsyncPeriodicBackgroundWorkerBase asyncWorker)
        {
            await ((Task)_doWorkAsyncMethod!.Invoke(asyncWorker, new object[] { workerContext }))
                .ConfigureAwait(false);
        }
        else if (worker is PeriodicBackgroundWorkerBase syncWorker)
        {
            _doWorkMethod!.Invoke(syncWorker, new object[] { workerContext });
        }
    }
}
