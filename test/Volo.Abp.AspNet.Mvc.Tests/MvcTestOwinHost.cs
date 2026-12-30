using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Microsoft.Owin.Builder;
using Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.Tests;

internal sealed class MvcTestOwinHost : IDisposable
{
    public AbpOwinBootstrapper Bootstrapper { get; }

    public IAppBuilder App { get; }

    public Func<IDictionary<string, object>, Task> Pipeline { get; }

    public TestState State { get; }

    private MvcTestOwinHost(
        AbpOwinBootstrapper bootstrapper,
        IAppBuilder app,
        Func<IDictionary<string, object>, Task> pipeline,
        TestState state)
    {
        Bootstrapper = bootstrapper;
        App = app;
        Pipeline = pipeline;
        State = state;
    }

    public static MvcTestOwinHost Create(
        Action<IServiceCollection>? configureServices = null,
        Action<AbpAspNetOwinOptions>? configureOwinOptions = null,
        Action<IAppBuilder>? configurePipeline = null,
        Action<AbpApplicationCreationOptions>? configureCreation = null)
    {
        AbpMvcStaticRegistration.ResetForTests();

        var state = new TestState();
        var app = new AppBuilder();
        AbpOwinBootstrapper? bootstrapper = null;

        var previousConfigureServicesAction = AbpAspNetMvcTestModule.ConfigureServicesAction;
        AbpAspNetMvcTestModule.ConfigureServicesAction = context =>
        {
            context.Services.AddSingleton(state);
            context.Services.AddScoped<ScopedTestDependency>();
            configureServices?.Invoke(context.Services);
        };

        try
        {
            bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetMvcTestModule>(options =>
            {
                configureCreation?.Invoke(options);
            });

            bootstrapper.Initialize();

            app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = bootstrapper;
            app.UseAbp(configureOwinOptions);
            configurePipeline?.Invoke(app);

            var pipeline = OwinTestHelper.BuildPipeline(app);
            return new MvcTestOwinHost(bootstrapper, app, pipeline, state);
        }
        catch
        {
            bootstrapper?.Dispose();
            AbpMvcStaticRegistration.ResetForTests();
            throw;
        }
        finally
        {
            AbpAspNetMvcTestModule.ConfigureServicesAction = previousConfigureServicesAction;
        }
    }

    public Task InvokeAsync()
    {
        return InvokeAsync(OwinTestHelper.CreateContext());
    }

    public Task InvokeAsync(IOwinContext context)
    {
        return Pipeline(context.Environment);
    }

    public void Dispose()
    {
        Bootstrapper.Dispose();
        AbpMvcStaticRegistration.ResetForTests();
    }
}
