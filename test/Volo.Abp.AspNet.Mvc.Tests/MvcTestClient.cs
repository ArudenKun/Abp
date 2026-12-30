using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.Tests;

/// <summary>
/// Creates an MVC-enabled OWIN host whose terminal middleware executes a controller action
/// through ASP.NET MVC's static controller factory and filters.
/// </summary>
internal sealed class MvcTestClient : IDisposable
{
    public MvcTestOwinHost Host { get; }

    public TestState State => Host.State;

    public MvcExecutionResult? LastResult { get; private set; }

    private MvcTestClient(MvcTestOwinHost host)
    {
        Host = host;
    }

    public static MvcTestClient Create(
        string controller = "MvcTest",
        string action = "Simple",
        Action<IServiceCollection>? configureServices = null,
        Action<AbpAspNetOwinOptions>? configureOwinOptions = null,
        Action<Controller>? configureController = null,
        Action<IAppBuilder>? configureBeforeMvc = null,
        bool isChildAction = false)
    {
        MvcTestClient? client = null;

        var host = MvcTestOwinHost.Create(
            configureServices: configureServices,
            configureOwinOptions: configureOwinOptions,
            configurePipeline: app =>
            {
                configureBeforeMvc?.Invoke(app);
                app.Run(async context =>
                {
                    client!.LastResult = await MvcTestRunner.ExecuteAsync(
                        context,
                        controller,
                        action,
                        configureController,
                        isChildAction
                    );
                });
            }
        );

        client = new MvcTestClient(host);
        return client;
    }

    public async Task<MvcExecutionResult> InvokeAsync(IOwinContext? context = null)
    {
        LastResult = null;
        await Host.InvokeAsync(context ?? OwinTestHelper.CreateContext());
        return LastResult!;
    }

    public void Dispose()
    {
        Host.Dispose();
    }
}
