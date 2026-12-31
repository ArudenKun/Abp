using System;
using System.Collections.Generic;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Hangfire;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireServiceCollectionExtensionsTests
{
    private sealed class TestService
    {
        public string Value { get; } = "resolved";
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
}
