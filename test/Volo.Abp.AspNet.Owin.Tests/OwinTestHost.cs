using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Builder;
using Owin;

namespace Volo.Abp.AspNet.Owin.Tests;

/// <summary>
/// Builds an OWIN host with the ABP pipeline and a test terminal middleware.
/// </summary>
internal sealed class OwinTestHost : IDisposable
{
    public AbpOwinBootstrapper Bootstrapper { get; }

    public IAppBuilder App { get; }

    public Func<IDictionary<string, object>, Task> Pipeline { get; }

    private OwinTestHost(
        AbpOwinBootstrapper bootstrapper,
        IAppBuilder app,
        Func<IDictionary<string, object>, Task> pipeline)
    {
        Bootstrapper = bootstrapper;
        App = app;
        Pipeline = pipeline;
    }

    public static OwinTestHost Create(
        Action<IAppBuilder>? configurePipeline = null,
        Action<IServiceCollection>? configureServices = null,
        Action<AbpAspNetOwinOptions>? configureOwinOptions = null,
        Action<AbpApplicationCreationOptions>? configureCreation = null)
    {
        var app = new AppBuilder();

        var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>(options =>
        {
            configureCreation?.Invoke(options);
            configureServices?.Invoke(options.Services);
        });

        try
        {
            bootstrapper.Initialize();

            app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = bootstrapper;
            app.UseAbp(configureOwinOptions);
            configurePipeline?.Invoke(app);

            var pipeline = OwinTestHelper.BuildPipeline(app);
            return new OwinTestHost(bootstrapper, app, pipeline);
        }
        catch
        {
            bootstrapper.Dispose();
            throw;
        }
    }

    public Task InvokeAsync()
    {
        return InvokeAsync(OwinTestHelper.CreateContext());
    }

    public Task InvokeAsync(Microsoft.Owin.IOwinContext context)
    {
        return Pipeline(context.Environment);
    }

    public void Dispose()
    {
        Bootstrapper.Dispose();
    }
}
