using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class HangfireBackgroundWorkerManagerTests
{
    [DisableConventionalRegistration]
    private sealed class TestManager : HangfireBackgroundWorkerManager
    {
        public TestManager()
            : base(null!)
        {
        }

        public string Cron(int period) => GetCron(period);
    }

    [Theory]
    [InlineData(1000, "*/1 * * * * *")]
    [InlineData(30000, "*/30 * * * * *")]
    [InlineData(59000, "*/59 * * * * *")]
    [InlineData(60000, "*/1 * * * *")]
    [InlineData(300000, "*/5 * * * *")]
    [InlineData(7200000, "0 */2 * * *")]
    [InlineData(172800000, "0 0 0 1/2 * *")]
    public void Should_Convert_Period_To_Cron_Expression(int period, string expectedCron)
    {
        var manager = new TestManager();

        Assert.Equal(expectedCron, manager.Cron(period));
    }
}
