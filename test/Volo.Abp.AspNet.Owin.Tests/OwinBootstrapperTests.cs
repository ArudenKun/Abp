using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Builder;
using Owin;
using Volo.Abp;
using Volo.Abp.AspNet.Owin.Middleware;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class OwinBootstrapperTests
{
    private sealed class Marker
    {
        public string Value { get; }

        public Marker(string value)
        {
            Value = value;
        }
    }

    [Fact]
    public void Module_Should_Depend_On_Owin_Module_And_Register_Middleware()
    {
        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        bootstrapper.Initialize();

        Assert.True(bootstrapper.IsInitialized);
        Assert.Same(bootstrapper, AbpOwinBootstrapper.Current);
        Assert.Contains(bootstrapper.Application.Modules, m => m.Type == typeof(AbpAspNetOwinModule));

        var services = bootstrapper.ServiceProvider;
        Assert.IsType<AbpOwinRequestScopeMiddleware>(services.GetRequiredService<AbpOwinRequestScopeMiddleware>());
        Assert.IsType<AbpOwinMultiTenancyMiddleware>(services.GetRequiredService<AbpOwinMultiTenancyMiddleware>());
        Assert.IsType<AbpOwinRequestLocalizationMiddleware>(services.GetRequiredService<AbpOwinRequestLocalizationMiddleware>());
        Assert.IsType<AbpOwinAuditingMiddleware>(services.GetRequiredService<AbpOwinAuditingMiddleware>());
        Assert.IsType<AbpOwinUnitOfWorkMiddleware>(services.GetRequiredService<AbpOwinUnitOfWorkMiddleware>());
    }

    [Fact]
    public void Configure_Action_Should_Be_Applied_When_Creating_Application()
    {
        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>(
            options => options.Services.AddSingleton(new Marker("configured"))
        );
        bootstrapper.Initialize();

        Assert.Equal("configured", bootstrapper.ServiceProvider.GetRequiredService<Marker>().Value);
    }

    [Fact]
    public void Configure_Action_Should_Apply_Application_Name()
    {
        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>(
            options => options.ApplicationName = "TestApp"
        );
        bootstrapper.Initialize();

        Assert.Equal(
            "TestApp",
            bootstrapper.ServiceProvider.GetRequiredService<IApplicationInfoAccessor>().ApplicationName
        );
    }

    [Fact]
    public void Environment_Should_Default_From_AspNet_Host_Environment()
    {
        var previousAspNetCoreEnvironment =
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var previousDotNetEnvironment =
            Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        try
        {
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Staging");

            using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
            bootstrapper.Initialize();

            Assert.Equal(
                "Staging",
                bootstrapper.ServiceProvider.GetRequiredService<IAbpHostEnvironment>().EnvironmentName
            );
        }
        finally
        {
            Environment.SetEnvironmentVariable(
                "ASPNETCORE_ENVIRONMENT",
                previousAspNetCoreEnvironment
            );
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", previousDotNetEnvironment);
        }
    }

    [Fact]
    public void Explicit_Environment_Should_Override_AspNet_Host_Environment()
    {
        var previousAspNetCoreEnvironment =
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var previousDotNetEnvironment =
            Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        try
        {
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Staging");

            using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>(
                options => options.Environment = "Custom"
            );
            bootstrapper.Initialize();

            Assert.Equal(
                "Custom",
                bootstrapper.ServiceProvider.GetRequiredService<IAbpHostEnvironment>().EnvironmentName
            );
        }
        finally
        {
            Environment.SetEnvironmentVariable(
                "ASPNETCORE_ENVIRONMENT",
                previousAspNetCoreEnvironment
            );
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", previousDotNetEnvironment);
        }
    }

    [Fact]
    public void Initialize_Should_Be_Idempotent()
    {
        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();

        bootstrapper.Initialize();
        bootstrapper.Initialize();

        Assert.True(bootstrapper.IsInitialized);
        Assert.Same(bootstrapper, AbpOwinBootstrapper.Current);
    }

    [Fact]
    public async Task Pipeline_Should_Work_With_Default_Dependency_Injection_Provider()
    {
        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        bootstrapper.Initialize();

        var app = new AppBuilder();
        app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = bootstrapper;
        app.UseAbp();

        var invoked = false;
        app.Run(context =>
        {
            invoked = true;
            Assert.NotNull(context.GetAbpRequestServices());
            return Task.CompletedTask;
        });

        await OwinTestHelper.BuildPipeline(app)(OwinTestHelper.CreateContext().Environment);

        Assert.True(invoked);
    }

    [Fact]
    public void Shutdown_Should_Clear_Current_And_Prevent_Reinitialization()
    {
        var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        bootstrapper.Initialize();

        bootstrapper.Shutdown();

        Assert.False(bootstrapper.IsInitialized);
        Assert.Null(AbpOwinBootstrapper.Current);
        Assert.Throws<AbpException>(() => bootstrapper.Initialize());

        bootstrapper.Dispose();
        Assert.True(bootstrapper.IsDisposed);
    }

    [Fact]
    public void Dispose_Should_Be_Idempotent_And_Clear_Current()
    {
        var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        bootstrapper.Initialize();
        Assert.Same(bootstrapper, AbpOwinBootstrapper.Current);

        bootstrapper.Dispose();
        bootstrapper.Dispose();

        Assert.True(bootstrapper.IsDisposed);
        Assert.False(bootstrapper.IsInitialized);
        Assert.Null(AbpOwinBootstrapper.Current);
        Assert.Throws<ObjectDisposedException>(() => bootstrapper.Initialize());
        bootstrapper.Shutdown();
    }

    [Fact]
    public void UseAbp_Generic_Should_Create_And_Initialize_Bootstrapper()
    {
        var app = new AppBuilder();
        try
        {
            app.UseAbp<AbpAspNetOwinTestModule>();

            var bootstrapper = Assert.IsType<AbpOwinBootstrapper>(
                app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey]
            );

            Assert.True(bootstrapper.IsInitialized);
            Assert.Same(bootstrapper, AbpOwinBootstrapper.Current);

            var secondApp = new AppBuilder();
            secondApp.UseAbp();

            Assert.Same(bootstrapper, secondApp.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey]);
        }
        finally
        {
            if (app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value) &&
                value is AbpOwinBootstrapper bootstrapper)
            {
                bootstrapper.Dispose();
            }
        }
    }

    [Fact]
    public void UseAbp_Generic_Should_Reuse_Existing_Bootstrapper_In_App_Properties()
    {
        using var existing = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        var app = new AppBuilder();
        app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = existing;

        app.UseAbp<AbpAspNetOwinTestModule>();

        Assert.True(existing.IsInitialized);
        Assert.Same(existing, app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey]);
    }

    [Fact]
    public void UseAbp_Generic_Should_Throw_When_Bootstrapper_Is_For_Another_Module()
    {
        using var existing = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>();
        var app = new AppBuilder();
        app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = existing;

        Assert.Throws<AbpInitializationException>(() => app.UseAbp<InvalidOwinStartupModule>());
        Assert.False(existing.IsInitialized);
    }

    [Fact]
    public void UseAbp_Without_Initialized_Application_Should_Throw()
    {
        AbpOwinBootstrapper.Current?.Dispose();

        var app = new AppBuilder();

        Assert.Throws<AbpInitializationException>(() => app.UseAbp());
    }

    [Fact]
    public void UseAbp_Should_Throw_When_Module_Does_Not_Depend_On_Owin_Module()
    {
        var app = new AppBuilder();
        try
        {
            Assert.Throws<AbpInitializationException>(() => app.UseAbp<InvalidOwinStartupModule>());
        }
        finally
        {
            if (app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value) &&
                value is AbpOwinBootstrapper bootstrapper)
            {
                bootstrapper.Dispose();
            }
        }
    }

    [Fact]
    public void UseAbp_Should_Be_Idempotent_For_The_Same_AppBuilder()
    {
        var app = new AppBuilder();
        try
        {
            app.UseAbp<AbpAspNetOwinTestModule>();
            app.UseAbp();

            Assert.True(app.Properties.ContainsKey(AbpOwinBootstrapper.AppBuilderPropertyKey));
        }
        finally
        {
            if (app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value) &&
                value is AbpOwinBootstrapper bootstrapper)
            {
                bootstrapper.Dispose();
            }
        }
    }
}
