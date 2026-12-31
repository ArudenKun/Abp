using System;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Hangfire;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireJobActivatorTests
{
    private sealed class ScopedDependency : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    private sealed class TestJob
    {
        public ScopedDependency Dependency { get; }

        public TestJob(ScopedDependency dependency)
        {
            Dependency = dependency;
        }
    }

    [Fact]
    public void Should_Resolve_Job_From_New_Service_Scope_Per_Activation()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedDependency>();
        services.AddTransient<TestJob>();
        using var provider = services.BuildServiceProvider();

        var activator = new AbpHangfireJobActivator(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider
        );

        TestJob firstJob;
        ScopedDependency firstDependency;

        using (var scope = activator.BeginScope((JobActivatorContext)null!))
        {
            firstJob = (TestJob)scope.Resolve(typeof(TestJob));
            firstDependency = firstJob.Dependency;
        }

        Assert.True(firstDependency.IsDisposed);

        using (var scope = activator.BeginScope((JobActivatorContext)null!))
        {
            var secondJob = (TestJob)scope.Resolve(typeof(TestJob));

            Assert.NotSame(firstJob, secondJob);
            Assert.NotSame(firstDependency, secondJob.Dependency);
            Assert.False(secondJob.Dependency.IsDisposed);
        }
    }
}
