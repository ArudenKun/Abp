using System;
using Hangfire;
using Hangfire.States;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class HangfireParityTests
{
    [Fact]
    public void Hangfire_Ports_Should_Not_Reference_AspNetCore_Hangfire_Package()
    {
        var assemblies = new[]
        {
            typeof(AbpHangfireModule).Assembly,
            typeof(AbpBackgroundJobsHangfireModule).Assembly,
            typeof(AbpBackgroundWorkersHangfireModule).Assembly,
        };

        foreach (var assembly in assemblies)
        {
            Assert.DoesNotContain(
                assembly.GetReferencedAssemblies(),
                reference =>
                    string.Equals(
                        reference.Name,
                        "Hangfire.AspNetCore",
                        StringComparison.OrdinalIgnoreCase
                    )
            );
        }
    }

    [Fact]
    public void Default_Options_Should_Match_Official_Defaults()
    {
        var options = new AbpHangfireOptions();

        Assert.Equal(string.Empty, options.DefaultQueuePrefix);
        Assert.Equal(50, options.MaxQueueNameLength);
        Assert.Equal(EnqueuedState.DefaultQueue, options.DefaultQueue);
        Assert.Null(options.ServerOptions);
        Assert.Null(options.AdditionalProcesses);
        Assert.Null(options.Storage);
        Assert.NotNull(options.BackgroundJobServerFactory);
    }
}
