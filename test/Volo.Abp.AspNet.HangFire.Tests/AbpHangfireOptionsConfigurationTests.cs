using Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireOptionsConfigurationTests
{
    private readonly AbpHangfireOptionsConfiguration _configuration = new();

    [Fact]
    public void Should_Leave_Defaults_When_Prefix_Is_Empty()
    {
        var options = new AbpHangfireOptions();

        _configuration.PostConfigure(null, options);

        Assert.Equal(string.Empty, options.DefaultQueuePrefix);
        Assert.Equal("default", options.DefaultQueue);
        Assert.Null(options.ServerOptions);
    }

    [Fact]
    public void Should_Normalize_Prefix_And_Create_Default_Queue()
    {
        var options = new AbpHangfireOptions
        {
            DefaultQueuePrefix = "Sample.App!"
        };

        _configuration.PostConfigure(null, options);

        Assert.Equal("sample_app_", options.DefaultQueuePrefix);
        Assert.Equal("sample_app_default", options.DefaultQueue);
        Assert.NotNull(options.ServerOptions);
        Assert.Equal(new[] { "sample_app_default" }, options.ServerOptions!.Queues);
    }

    [Fact]
    public void Should_Prefix_Configured_Queues_And_Select_Default_Queue()
    {
        var options = new AbpHangfireOptions
        {
            DefaultQueuePrefix = "sample",
            ServerOptions = new BackgroundJobServerOptions
            {
                Queues = new[] { "critical", "default" }
            }
        };

        _configuration.PostConfigure(null, options);

        Assert.Equal(new[] { "sample_critical", "sample_default" }, options.ServerOptions!.Queues);
        Assert.Equal("sample_default", options.DefaultQueue);
    }

    [Fact]
    public void Should_Select_First_Queue_When_No_Default_Queue_Is_Configured()
    {
        var options = new AbpHangfireOptions
        {
            DefaultQueuePrefix = "sample",
            ServerOptions = new BackgroundJobServerOptions
            {
                Queues = new[] { "critical", "low" }
            }
        };

        _configuration.PostConfigure(null, options);

        Assert.Equal(new[] { "sample_critical", "sample_low" }, options.ServerOptions!.Queues);
        Assert.Equal("sample_critical", options.DefaultQueue);
    }

    [Fact]
    public void Should_Throw_When_Normalized_Prefix_Is_Empty()
    {
        var options = new AbpHangfireOptions
        {
            DefaultQueuePrefix = "!!!"
        };

        Assert.Throws<AbpException>(() => _configuration.PostConfigure(null, options));
    }

    [Fact]
    public void Should_Throw_When_Queue_Name_Exceeds_Max_Length()
    {
        var options = new AbpHangfireOptions
        {
            DefaultQueuePrefix = "sample",
            MaxQueueNameLength = 10
        };

        Assert.Throws<AbpException>(() => _configuration.PostConfigure(null, options));
    }
}
