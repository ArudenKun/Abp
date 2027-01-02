using System;
using System.Threading;
using System.Threading.Tasks;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Xunit;
using MicrosoftOptions = Microsoft.Extensions.Options.Options;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class HangfireBackgroundWorkerAdapterTests
{
    [Fact]
    public void Adapter_Should_Copy_Worker_Metadata_And_Options()
    {
        var adapter = new HangfirePeriodicBackgroundWorkerAdapter<NamedTestWorker>(
            MicrosoftOptions.Create(
                new AbpHangfirePeriodicBackgroundWorkerAdapterOptions
                {
                    TimeZone = TimeZoneInfo.Utc,
                    Queue = "reports",
                }
            )
        );

        Assert.Equal("NamedTestWorker", adapter.RecurringJobId);
        Assert.Equal(TimeZoneInfo.Utc, adapter.TimeZone);
        Assert.Equal("reports", adapter.Queue);
    }

    [Fact]
    public async Task Adapter_Should_Execute_Async_Periodic_Worker()
    {
        var services = new ServiceCollection();
        services.AddSingleton<AbpAsyncTimer>();
        services.AddSingleton<NamedTestWorker>();
        using var serviceProvider = services.BuildServiceProvider();

        var adapter = new HangfirePeriodicBackgroundWorkerAdapter<NamedTestWorker>(
            MicrosoftOptions.Create(new AbpHangfirePeriodicBackgroundWorkerAdapterOptions())
        )
        {
            ServiceProvider = serviceProvider,
        };
        using var cancellationTokenSource = new CancellationTokenSource();

        await adapter.DoWorkAsync(cancellationTokenSource.Token);

        var worker = serviceProvider.GetRequiredService<NamedTestWorker>();
        Assert.True(worker.Executed);
        Assert.Equal(cancellationTokenSource.Token, worker.CancellationToken);
        Assert.Same(serviceProvider, worker.WorkerContextServiceProvider);
    }
}

[BackgroundWorkerName("NamedTestWorker")]
public class NamedTestWorker : AsyncPeriodicBackgroundWorkerBase
{
    public bool Executed { get; private set; }

    public CancellationToken CancellationToken { get; private set; }

    public IServiceProvider WorkerContextServiceProvider { get; private set; } = default!;

    public NamedTestWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
    }

    protected override Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Executed = true;
        CancellationToken = workerContext.CancellationToken;
        WorkerContextServiceProvider = workerContext.ServiceProvider;
        return Task.CompletedTask;
    }
}
