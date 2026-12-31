using System.Threading;
using Hangfire;
using Hangfire.Common;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Xunit;
using MicrosoftOptions = Microsoft.Extensions.Options.Options;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpDashboardOptionsProviderTests
{
    [BackgroundJobName("BookReport")]
    public class ReportArgs
    {
    }

    public class ReportJob : IAsyncBackgroundJob<ReportArgs>
    {
        public System.Threading.Tasks.Task ExecuteAsync(ReportArgs args) =>
            System.Threading.Tasks.Task.CompletedTask;
    }

    public class FallbackService
    {
        public void Run()
        {
        }
    }

    [Fact]
    public void Should_Use_Background_Job_Name_For_Adapter_Jobs()
    {
        var options = new AbpBackgroundJobOptions();
        options.AddJob(typeof(ReportJob));

        var provider = new AbpDashboardOptionsProvider(MicrosoftOptions.Create(options));
        var dashboardOptions = provider.Get();

        var args = new ReportArgs();
        var job = Job.FromExpression<HangfireJobExecutionAdapter<ReportArgs>>(
            adapter => adapter.ExecuteAsync("sample_default", args, CancellationToken.None)
        );

        Assert.Equal("BookReport", dashboardOptions.DisplayNameFunc!(null!, job));
    }

    [Fact]
    public void Should_Fallback_To_Default_Job_Display_Name()
    {
        var options = new AbpBackgroundJobOptions();
        var provider = new AbpDashboardOptionsProvider(MicrosoftOptions.Create(options));
        var dashboardOptions = provider.Get();

        var job = Job.FromExpression<FallbackService>(service => service.Run());

        Assert.Contains(nameof(FallbackService), dashboardOptions.DisplayNameFunc!(null!, job));
    }
}
