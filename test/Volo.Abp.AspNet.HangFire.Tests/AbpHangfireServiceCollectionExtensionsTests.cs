using System;
using System.Collections.Generic;
using Hangfire;
using Hangfire.Common;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.AspNet.Hangfire;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireServiceCollectionExtensionsTests
{
    private sealed class TestService
    {
        public string Value { get; } = "resolved";
    }

    private sealed class StubJobStorage : JobStorage
    {
        public override IStorageConnection GetConnection()
        {
            throw new NotSupportedException();
        }

        public override IMonitoringApi GetMonitoringApi()
        {
            throw new NotSupportedException();
        }
    }

    [Fact]
    public void Should_Compose_Configuration_Actions_And_Provide_ServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestService>();

        var calls = new List<string>();

        services.AddAbpHangfire(configuration =>
        {
            calls.Add("sync");
        });

        services.AddAbpHangfire((serviceProvider, configuration) =>
        {
            calls.Add("provider:" + serviceProvider.GetRequiredService<TestService>().Value);
        });

        using var serviceProvider = services.BuildServiceProvider();

        var configuration = serviceProvider.GetRequiredService<IGlobalConfiguration>();

        Assert.NotNull(configuration);
        Assert.Equal(new[] { "sync", "provider:resolved" }, calls);
    }

    [Fact]
    public void Should_Resolve_Storage_And_Activator_From_Configured_Storage()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        var storage = new StubJobStorage();

        services.AddAbpHangfire(configuration =>
        {
            configuration.UseStorage(storage);
        });

        using var serviceProvider = services.BuildServiceProvider();

        Assert.NotNull(serviceProvider.GetRequiredService<IGlobalConfiguration>());
        Assert.Same(storage, serviceProvider.GetRequiredService<JobStorage>());
        Assert.IsType<AbpHangfireJobActivator>(serviceProvider.GetRequiredService<JobActivator>());
        Assert.NotNull(serviceProvider.GetRequiredService<IJobFilterProvider>());
        Assert.IsType<DefaultTimeZoneResolver>(serviceProvider.GetRequiredService<ITimeZoneResolver>());
    }
}
