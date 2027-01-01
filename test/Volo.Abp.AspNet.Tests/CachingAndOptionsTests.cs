using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Caching;
using Volo.Abp.Caching.Hybrid;
using Volo.Abp.Modularity;
using Volo.Abp.Options;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class HybridCacheTestItem
{
    public string Value { get; set; } = string.Empty;
}

public class ValidatedTestOptions
{
    public int Number { get; set; } = 5;
}

public class ValidatedTestOptionsManager : AbpDynamicOptionsManager<ValidatedTestOptions>
{
    public ValidatedTestOptionsManager(IOptionsFactory<ValidatedTestOptions> factory)
        : base(factory)
    {
    }

    protected override Task OverrideOptionsAsync(string name, ValidatedTestOptions options)
    {
        options.Number = 7;
        return Task.CompletedTask;
    }
}

[DependsOn(typeof(AbpAspNetTestModule), typeof(AbpCachingModule))]
public class CachingAndOptionsTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Configure<ValidatedTestOptions>(options => options.Number = 5);
        context.Services
            .AddOptions<ValidatedTestOptions>()
            .Validate(
                options => options.Number >= 1 && options.Number <= 10,
                "Number must be between 1 and 10."
            );
        context.Services.AddAbpDynamicOptions<
            ValidatedTestOptions,
            ValidatedTestOptionsManager
        >();
    }
}

[DependsOn(typeof(AbpAspNetTestModule), typeof(AbpCachingModule))]
public class InvalidCachingAndOptionsTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Configure<ValidatedTestOptions>(options => options.Number = 99);
        context.Services
            .AddOptions<ValidatedTestOptions>()
            .Validate(
                options => options.Number >= 1 && options.Number <= 10,
                "Number must be between 1 and 10."
            );
    }
}

public class CachingAndOptionsTests
{
    [Fact]
    public async Task HybridCache_Should_Be_Available_On_Net48()
    {
        using var app = AbpApplicationFactory.Create<CachingAndOptionsTestModule>();
        app.Initialize();

        var cache = app.ServiceProvider.GetRequiredService<IHybridCache<HybridCacheTestItem>>();
        var calls = 0;

        var first = await cache.GetOrCreateAsync(
            "test-key",
            () =>
            {
                calls++;
                return Task.FromResult(new HybridCacheTestItem { Value = "first" });
            }
        );
        var second = await cache.GetOrCreateAsync(
            "test-key",
            () =>
            {
                calls++;
                return Task.FromResult(new HybridCacheTestItem { Value = "second" });
            }
        );

        Assert.NotNull(first);
        Assert.Equal("first", first!.Value);
        Assert.Equal("first", second!.Value);
        Assert.Equal(1, calls);

        await cache.RemoveAsync("test-key");
        var third = await cache.GetOrCreateAsync(
            "test-key",
            () =>
            {
                calls++;
                return Task.FromResult(new HybridCacheTestItem { Value = "third" });
            }
        );
        Assert.Equal("third", third!.Value);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task DynamicOptions_Should_Use_Override_And_Options_Validation()
    {
        using var app = AbpApplicationFactory.Create<CachingAndOptionsTestModule>();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<ValidatedTestOptions>>();
        Assert.IsType<ValidatedTestOptionsManager>(options);
        Assert.Equal(5, options.Value.Number);

        await options.SetAsync();
        Assert.Equal(7, options.Value.Number);
    }

    [Fact]
    public void Options_Validation_Should_Throw_For_Invalid_Options()
    {
        using var app = AbpApplicationFactory.Create<InvalidCachingAndOptionsTestModule>();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<ValidatedTestOptions>>();

        var exception = Assert.Throws<OptionsValidationException>(() => _ = options.Value);
        Assert.Contains("Number must be between 1 and 10.", exception.Message);
    }
}
