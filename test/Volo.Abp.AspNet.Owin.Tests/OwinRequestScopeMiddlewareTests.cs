using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Microsoft.Owin.Builder;
using Owin;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

internal sealed class ScopeTracker
{
    public int Created { get; private set; }

    public int Disposed { get; private set; }

    public void OnCreated()
    {
        Created++;
    }

    public void OnDisposed()
    {
        Disposed++;
    }
}

internal sealed class ScopedProbe : IDisposable
{
    private readonly ScopeTracker _tracker;

    public Guid Id { get; } = Guid.NewGuid();

    public bool IsDisposed { get; private set; }

    public ScopedProbe(ScopeTracker tracker)
    {
        _tracker = tracker;
        tracker.OnCreated();
    }

    public void Dispose()
    {
        IsDisposed = true;
        _tracker.OnDisposed();
    }
}

public class OwinRequestScopeMiddlewareTests
{
    public OwinRequestScopeMiddlewareTests()
    {
        HttpContext.Current = null;
    }

    private static void RegisterScopeServices(IServiceCollection services, ScopeTracker tracker)
    {
        services.AddSingleton(tracker);
        services.AddScoped<ScopedProbe>();
    }

    [Fact]
    public async Task Request_Should_Set_Ambient_Context_And_Request_Services()
    {
        var tracker = new ScopeTracker();
        ScopedProbe? capturedProbe = null;

        using var host = OwinTestHost.Create(
            configureServices: services => RegisterScopeServices(services, tracker),
            configurePipeline: app => app.Run(context =>
            {
                var requestServices = context.GetAbpRequestServices();
                var accessor = requestServices.GetRequiredService<IOwinContextAccessor>();

                Assert.NotNull(accessor.Context);
                Assert.Same(context.Environment, accessor.Context!.Environment);
                Assert.Same(requestServices, accessor.Context.GetAbpRequestServices());
                Assert.Same(
                    requestServices,
                    requestServices.GetRequiredService<IClientScopeServiceProviderAccessor>().ServiceProvider
                );

                var probe1 = requestServices.GetRequiredService<ScopedProbe>();
                var probe2 = context.GetAbpRequestServices().GetRequiredService<ScopedProbe>();
                Assert.Same(probe1, probe2);
                capturedProbe = probe1;

                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext();

        await host.InvokeAsync(context);

        Assert.NotNull(capturedProbe);
        Assert.True(capturedProbe!.IsDisposed);
        Assert.Equal(1, tracker.Created);
        Assert.Equal(1, tracker.Disposed);
        Assert.Null(context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey));

        var rootAccessor = host.Bootstrapper.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        Assert.Null(rootAccessor.Context);
    }

    [Fact]
    public async Task Each_Request_Should_Get_Its_Own_Scope_And_Dispose_It()
    {
        var tracker = new ScopeTracker();
        var probeIds = new List<Guid>();

        using var host = OwinTestHost.Create(
            configureServices: services => RegisterScopeServices(services, tracker),
            configurePipeline: app => app.Run(context =>
            {
                var probe = context.GetAbpRequestServices().GetRequiredService<ScopedProbe>();
                probeIds.Add(probe.Id);
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync();
        await host.InvokeAsync();

        Assert.Equal(2, tracker.Created);
        Assert.Equal(2, tracker.Disposed);
        Assert.Equal(2, probeIds.Count);
        Assert.NotEqual(probeIds[0], probeIds[1]);
    }

    [Fact]
    public async Task Scope_Should_Be_Disposed_And_Context_Restored_When_Downstream_Throws()
    {
        var tracker = new ScopeTracker();

        using var host = OwinTestHost.Create(
            configureServices: services => RegisterScopeServices(services, tracker),
            configurePipeline: app => app.Run(context =>
            {
                context.GetAbpRequestServices().GetRequiredService<ScopedProbe>();
                throw new InvalidOperationException("downstream failure");
            })
        );

        var context = OwinTestHelper.CreateContext();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.InvokeAsync(context)
        );

        Assert.Equal("downstream failure", exception.Message);
        Assert.Equal(1, tracker.Created);
        Assert.Equal(1, tracker.Disposed);
        Assert.Null(context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey));

        var rootAccessor = host.Bootstrapper.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        Assert.Null(rootAccessor.Context);
    }

    [Fact]
    public async Task Ambient_Context_Should_Be_Restored_To_Outer_Context()
    {
        IOwinContext? contextSeenByMiddleware = null;

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                contextSeenByMiddleware = context;
                return Task.CompletedTask;
            })
        );

        var rootAccessor = host.Bootstrapper.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var outerContext = OwinTestHelper.CreateContext(path: "/outer");
        var innerContext = OwinTestHelper.CreateContext(path: "/inner");

        using (rootAccessor.Change(outerContext))
        {
            Assert.Same(outerContext, rootAccessor.Context);

            await host.InvokeAsync(innerContext);

            Assert.NotNull(contextSeenByMiddleware);
            Assert.Same(innerContext.Environment, contextSeenByMiddleware!.Environment);
            Assert.Same(outerContext, rootAccessor.Context);
        }

        Assert.Null(rootAccessor.Context);
    }

    [Fact]
    public async Task Request_Services_Key_Should_Be_Restored_When_Already_Set()
    {
        IServiceProvider? previousServices = null;
        IServiceProvider? requestServices = null;

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                requestServices = context.GetAbpRequestServices();
                return Task.CompletedTask;
            })
        );

        previousServices = host.Bootstrapper.ServiceProvider;
        var context = OwinTestHelper.CreateContext();
        context.Set(AbpAspNetConsts.RequestServicesKey, previousServices);

        await host.InvokeAsync(context);

        Assert.NotNull(requestServices);
        Assert.NotSame(previousServices, requestServices);
        Assert.Same(previousServices, context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey));
    }

    [Fact]
    public async Task UseAbp_Should_Not_Create_Duplicate_Scopes_When_Called_Twice()
    {
        var tracker = new ScopeTracker();

        using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetOwinTestModule>(options =>
        {
            RegisterScopeServices(options.Services, tracker);
        });
        bootstrapper.Initialize();

        var app = new AppBuilder();
        app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = bootstrapper;
        app.UseAbp();
        app.UseAbp();

        var invoked = 0;
        app.Run(context =>
        {
            invoked++;
            context.GetAbpRequestServices().GetRequiredService<ScopedProbe>();
            return Task.CompletedTask;
        });

        var pipeline = OwinTestHelper.BuildPipeline(app);
        await pipeline(OwinTestHelper.CreateContext().Environment);

        Assert.Equal(1, invoked);
        Assert.Equal(1, tracker.Created);
        Assert.Equal(1, tracker.Disposed);
    }

    [Fact]
    public void GetAbpRequestServices_Should_Throw_When_Not_Initialized()
    {
        var context = OwinTestHelper.CreateContext();

        var exception = Assert.Throws<AbpException>(() => context.GetAbpRequestServices());

        Assert.Contains("request service scope", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
