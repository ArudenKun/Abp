using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Tests;

internal static class TestAppHelper
{
    public static IAbpApplicationWithInternalServiceProvider Create<TModule>(
        Action<IServiceCollection>? configureServices = null,
        IDictionary<string, string?>? settings = null)
        where TModule : IAbpModule
    {
        return AbpApplicationFactory.Create<TModule>(options =>
        {
            if (settings != null && settings.Count > 0)
            {
                options.Services.AddSingleton<IConfiguration>(
                    new ConfigurationBuilder()
                        .AddInMemoryCollection(settings)
                        .Build()
                );
            }

            configureServices?.Invoke(options.Services);
        });
    }

    public static IAbpApplicationWithInternalServiceProvider Create(
        Action<IServiceCollection>? configureServices = null,
        IDictionary<string, string?>? settings = null)
    {
        return Create<AbpAspNetTestModule>(configureServices, settings);
    }
}
