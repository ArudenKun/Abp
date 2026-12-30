using System;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Builder;
using Owin;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class AbpWebApplicationTests : IDisposable
{
    private sealed class Marker
    {
        public string Value { get; }

        public Marker(string value)
        {
            Value = value;
        }
    }

    private sealed class TestWebApplication : AbpWebApplication<AbpAspNetOwinTestModule>
    {
        public int SetCurrentCultureCallCount { get; private set; }

        protected override void SetCurrentCulture()
        {
            base.SetCurrentCulture();
            SetCurrentCultureCallCount++;
        }

        public void RaiseApplicationStart()
        {
            Application_Start(this, EventArgs.Empty);
        }

        public void RaiseApplicationEnd()
        {
            Application_End(this, EventArgs.Empty);
        }

        public void RaisePostAuthenticateRequest()
        {
            Application_PostAuthenticateRequest(this, EventArgs.Empty);
        }
    }

    public AbpWebApplicationTests()
    {
        HttpContext.Current = null;
        AbpWebApplication<AbpAspNetOwinTestModule>.ResetForTests();
    }

    public void Dispose()
    {
        AbpWebApplication<AbpAspNetOwinTestModule>.ResetForTests();
    }

    [Fact]
    public async Task Application_Start_Should_Initialize_Bootstrapper_Shared_With_UseAbp()
    {
        try
        {
            var webApplication = new TestWebApplication();

            webApplication.RaiseApplicationStart();

            var bootstrapper = AbpWebApplication<AbpAspNetOwinTestModule>.Bootstrapper;
            Assert.True(bootstrapper.IsInitialized);
            Assert.Same(bootstrapper, AbpOwinBootstrapper.Current);

            webApplication.RaisePostAuthenticateRequest();
            Assert.Equal(1, webApplication.SetCurrentCultureCallCount);

            var app = new AppBuilder();
            app.UseAbp();

            Assert.Same(bootstrapper, app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey]);

            var invoked = false;
            app.Run(context =>
            {
                invoked = true;
                Assert.NotNull(context.GetAbpRequestServices());
                return Task.CompletedTask;
            });

            await OwinTestHelper.BuildPipeline(app)(
                OwinTestHelper.CreateContext(method: "POST").Environment
            );

            Assert.True(invoked);

            webApplication.RaiseApplicationEnd();

            Assert.True(bootstrapper.IsDisposed);
            Assert.Null(AbpOwinBootstrapper.Current);
        }
        finally
        {
            AbpWebApplication<AbpAspNetOwinTestModule>.ResetForTests();
        }
    }

    [Fact]
    public void ConfigureBootstrapper_Should_Be_Applied_Before_Initialization()
    {
        try
        {
            AbpWebApplication<AbpAspNetOwinTestModule>.ConfigureBootstrapper(options =>
            {
                options.Services.AddSingleton(new Marker("configured"));
            });

            var webApplication = new TestWebApplication();
            webApplication.RaiseApplicationStart();

            var bootstrapper = AbpWebApplication<AbpAspNetOwinTestModule>.Bootstrapper;
            Assert.Equal(
                "configured",
                bootstrapper.ServiceProvider.GetRequiredService<Marker>().Value
            );

            webApplication.RaiseApplicationEnd();
            Assert.True(bootstrapper.IsDisposed);
        }
        finally
        {
            AbpWebApplication<AbpAspNetOwinTestModule>.ResetForTests();
        }
    }

    [Fact]
    public void ConfigureBootstrapper_Should_Throw_After_Bootstrapper_Is_Created()
    {
        try
        {
            var webApplication = new TestWebApplication();
            webApplication.RaiseApplicationStart();

            Assert.Throws<AbpException>(() =>
                AbpWebApplication<AbpAspNetOwinTestModule>.ConfigureBootstrapper(_ => { })
            );

            webApplication.RaiseApplicationEnd();
        }
        finally
        {
            AbpWebApplication<AbpAspNetOwinTestModule>.ResetForTests();
        }
    }

    [Fact]
    public void Application_End_Should_Not_Throw_When_Not_Started()
    {
        var webApplication = new TestWebApplication();

        webApplication.RaiseApplicationEnd();

        Assert.Null(AbpOwinBootstrapper.Current);
    }
}
