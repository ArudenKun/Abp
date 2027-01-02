using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Builder;
using Moq;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.SignalR.Tests;

public class SignalRIntegrationTests
{
    [Fact]
    public void HubActivator_Should_Resolve_Hub_With_DI_Dependencies()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        using var hub = activator.Create(new HubDescriptor
        {
            HubType = typeof(TestChatHub),
            Name = "TestChat"
        });

        Assert.NotNull(hub);
        Assert.IsAssignableFrom<TestChatHub>(hub);
    }

    [Fact]
    public void HubActivator_Should_Inject_Properties_For_Di_Resolved_Hub()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        var hub = Assert.IsAssignableFrom<PropertyInjectedHub>(activator.Create(new HubDescriptor
        {
            HubType = typeof(PropertyInjectedHub),
            Name = "PropertyInjected"
        }));

        Assert.NotNull(hub.LazyServiceProvider);
        Assert.NotNull(hub.ServiceProvider);
    }

    [Fact]
    public void HubActivator_Should_Inject_Properties_For_Fallback_Hub()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedHubValue>();
        var env = new Dictionary<string, object>
        {
            [AbpAspNetConsts.RequestServicesKey] = scope.ServiceProvider
        };
        using var ambientScope = app.ServiceProvider
            .GetRequiredService<IOwinContextAccessor>()
            .Change(new Microsoft.Owin.OwinContext(env));

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        var hub = Assert.IsAssignableFrom<FallbackPropertyHub>(activator.Create(new HubDescriptor
        {
            HubType = typeof(FallbackPropertyHub),
            Name = "FallbackProperty"
        }));

        Assert.NotNull(hub.LazyServiceProvider);
        Assert.NotNull(hub.ServiceProvider);
        Assert.Same(
            scopedValue,
            hub.ServiceProvider.GetRequiredService<ScopedHubValue>()
        );
        Assert.Same(
            scopedValue,
            hub.LazyServiceProvider.LazyGetRequiredService<ScopedHubValue>()
        );
    }

    [Fact]
    public void UserIdProvider_Should_Resolve_Abp_UserId_Claim()
    {
        var userId = Guid.NewGuid().ToString();
        var request = new Mock<IRequest>();
        request.SetupGet(r => r.User).Returns(new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim(AbpClaimTypes.UserId, userId) }, "Test")
        ));

        var provider = new AbpSignalRUserIdProvider();
        Assert.Equal(userId, provider.GetUserId(request.Object));
    }

    [Fact]
    public async Task HubPipelineModule_Should_Establish_OwinContext_Principal_And_UnitOfWork()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var pipelineModule = app.ServiceProvider.GetRequiredService<AbpSignalRHubPipelineModule>();
        var userId = Guid.NewGuid().ToString();
        var env = new Dictionary<string, object>
        {
            ["owin.RequestMethod"] = "POST",
            ["owin.RequestScheme"] = "http",
            ["owin.RequestPath"] = "/signalr",
            ["owin.RequestHeaders"] = new Dictionary<string, string[]>(),
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>()
        };

        var request = new Mock<IRequest>();
        request.SetupGet(r => r.Environment).Returns(env);
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim(AbpClaimTypes.UserId, userId) }, "Test")
        );

        var hub = new TestChatHub(
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>(),
            app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
        )
        {
            Context = new HubCallerContext(request.Object, "conn-1")
        };
        request.SetupGet(r => r.User).Returns(principal);

        var invokerContext = new Mock<IHubIncomingInvokerContext>();
        invokerContext.SetupGet(c => c.Hub).Returns(hub);

        var invoked = pipelineModule.BuildIncoming(async ctx =>
        {
            var testHub = (TestChatHub)ctx.Hub;
            return await testHub.EchoAsync("hello");
        });

        var result = await invoked(invokerContext.Object);
        Assert.Equal($"hello:{userId}:uow=True", result);
        Assert.False(env.ContainsKey(AbpAspNetConsts.RequestServicesKey));
    }

    [Fact]
    public async Task HubPipelineModule_Should_Reuse_Owin_Request_Scope()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();
        using var requestScope = app.ServiceProvider.CreateScope();

        var pipelineModule = app.ServiceProvider.GetRequiredService<AbpSignalRHubPipelineModule>();
        var env = new Dictionary<string, object>
        {
            ["owin.RequestMethod"] = "POST",
            ["owin.RequestScheme"] = "http",
            ["owin.RequestPath"] = "/signalr",
            ["owin.RequestHeaders"] = new Dictionary<string, string[]>(),
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>(),
            [AbpAspNetConsts.RequestServicesKey] = requestScope.ServiceProvider
        };

        var request = new Mock<IRequest>();
        request.SetupGet(r => r.Environment).Returns(env);
        var hub = new TestChatHub(
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>(),
            app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
        )
        {
            Context = new HubCallerContext(request.Object, "conn-scope")
        };

        var invokerContext = new Mock<IHubIncomingInvokerContext>();
        invokerContext.SetupGet(c => c.Hub).Returns(hub);

        var invoked = pipelineModule.BuildIncoming(async ctx =>
        {
            var owinContext = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>().Context;
            Assert.Same(
                requestScope.ServiceProvider,
                owinContext!.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey)
            );

            var uowManager = app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
            Assert.NotNull(uowManager.Current);
            return await Task.FromResult<object>("ok");
        });

        Assert.Equal("ok", await invoked(invokerContext.Object));
        Assert.Same(
            requestScope.ServiceProvider,
            env[AbpAspNetConsts.RequestServicesKey]
        );
    }

    [Fact]
    public async Task HubPipelineModule_Should_Rollback_UnitOfWork_When_Hub_Method_Throws()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var pipelineModule = app.ServiceProvider.GetRequiredService<AbpSignalRHubPipelineModule>();
        var env = new Dictionary<string, object>
        {
            ["owin.RequestMethod"] = "POST",
            ["owin.RequestScheme"] = "http",
            ["owin.RequestPath"] = "/signalr",
            ["owin.RequestHeaders"] = new Dictionary<string, string[]>(),
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>()
        };

        var request = new Mock<IRequest>();
        request.SetupGet(r => r.Environment).Returns(env);
        var hub = new TestChatHub(
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>(),
            app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
        )
        {
            Context = new HubCallerContext(request.Object, "conn-rollback")
        };

        var invokerContext = new Mock<IHubIncomingInvokerContext>();
        invokerContext.SetupGet(c => c.Hub).Returns(hub);

        IUnitOfWork? captured = null;
        var invoked = pipelineModule.BuildIncoming(ctx =>
        {
            captured = app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Current;
            throw new InvalidOperationException("Hub failure");
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => invoked(invokerContext.Object));
        Assert.NotNull(captured);
        Assert.False(captured!.IsCompleted);
        Assert.True(captured.IsDisposed);
        Assert.False(env.ContainsKey(AbpAspNetConsts.RequestServicesKey));
    }

    [Fact]
    public async Task HubPipelineModule_Should_Replace_Disposed_Request_Services_And_Remove_Key_After_Invocation()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var pipelineModule = app.ServiceProvider.GetRequiredService<AbpSignalRHubPipelineModule>();
        var disposedScope = app.ServiceProvider.CreateScope();
        var disposedServices = disposedScope.ServiceProvider;
        disposedScope.Dispose();

        var env = new Dictionary<string, object>
        {
            ["owin.RequestMethod"] = "POST",
            ["owin.RequestScheme"] = "http",
            ["owin.RequestPath"] = "/signalr",
            ["owin.RequestHeaders"] = new Dictionary<string, string[]>(),
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>(),
            [AbpAspNetConsts.RequestServicesKey] = disposedServices
        };

        var request = new Mock<IRequest>();
        request.SetupGet(r => r.Environment).Returns(env);
        var hub = new TestChatHub(
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>(),
            app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
        )
        {
            Context = new HubCallerContext(request.Object, "conn-disposed")
        };

        var invokerContext = new Mock<IHubIncomingInvokerContext>();
        invokerContext.SetupGet(c => c.Hub).Returns(hub);

        var invoked = pipelineModule.BuildIncoming(ctx => Task.FromResult<object>("ok"));

        Assert.Equal("ok", await invoked(invokerContext.Object));
        Assert.False(env.ContainsKey(AbpAspNetConsts.RequestServicesKey));
    }

    [Fact]
    public void HubActivator_Should_Fallback_To_Root_When_Owin_Request_Services_Are_Disposed()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetSignalRTestModule>();
        app.Initialize();

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        var disposedScope = app.ServiceProvider.CreateScope();
        var disposedServices = disposedScope.ServiceProvider;
        disposedScope.Dispose();

        var env = new Dictionary<string, object>
        {
            [AbpAspNetConsts.RequestServicesKey] = disposedServices
        };

        using var ambientScope = app.ServiceProvider
            .GetRequiredService<IOwinContextAccessor>()
            .Change(new Microsoft.Owin.OwinContext(env));

        using var hub = activator.Create(new HubDescriptor
        {
            HubType = typeof(TestChatHub),
            Name = "TestChat"
        });

        Assert.IsAssignableFrom<TestChatHub>(hub);
    }

    [Fact]
    public void UseAbp_Should_Only_Add_Pipeline_Module_Once()
    {
        AbpSignalRExtensions.ResetForTests();
        try
        {
            using var bootstrapper = AbpOwinBootstrapper.Create<AbpAspNetSignalRTestModule>();
            bootstrapper.Initialize();

            var before = GetHubPipelineModuleCount();

            new HubConfiguration().UseAbp(bootstrapper.ServiceProvider);
            new HubConfiguration().UseAbp(bootstrapper.ServiceProvider);

            Assert.Equal(before + 1, GetHubPipelineModuleCount());
        }
        finally
        {
            AbpSignalRExtensions.ResetForTests();
        }
    }

    [Fact]
    public void UseAbpSignalR_Should_Configure_HubConfiguration_On_AppBuilder()
    {
        AbpSignalRExtensions.ResetForTests();
        try
        {
            var appBuilder = new AppBuilder();
            appBuilder.UseAbp<AbpAspNetSignalRTestModule>();
            var hubConfig = new HubConfiguration();
            appBuilder.UseAbpSignalR(hubConfig);

            Assert.NotNull(hubConfig.Resolver.Resolve<IHubActivator>());
            Assert.NotNull(hubConfig.Resolver.Resolve<IUserIdProvider>());
        }
        finally
        {
            AbpOwinBootstrapper.Current?.Dispose();
            AbpSignalRExtensions.ResetForTests();
        }
    }

    private static int GetHubPipelineModuleCount()
    {
        var hubPipeline = GlobalHost.HubPipeline;
        var field = hubPipeline.GetType().GetField("_modules", BindingFlags.Instance | BindingFlags.NonPublic);
        var modules = field?.GetValue(hubPipeline);
        return modules is System.Collections.ICollection collection ? collection.Count : 0;
    }
}

public class ScopedHubValue : IScopedDependency
{
}

public class PropertyInjectedHub : Hub, ITransientDependency
{
    public IAbpLazyServiceProvider LazyServiceProvider { get; set; } = default!;

    public IServiceProvider ServiceProvider { get; set; } = default!;
}

[DisableConventionalRegistration]
public class FallbackPropertyHub : Hub
{
    public IAbpLazyServiceProvider LazyServiceProvider { get; set; } = default!;

    public IServiceProvider ServiceProvider { get; set; } = default!;
}

public class TestChatHub : Hub, ITransientDependency
{
    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public TestChatHub(
        ICurrentPrincipalAccessor principalAccessor,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _principalAccessor = principalAccessor;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public Task<string> EchoAsync(string message)
    {
        var userId = _principalAccessor.Principal?.FindFirst(AbpClaimTypes.UserId)?.Value;
        var hasUow = _unitOfWorkManager.Current != null;
        return Task.FromResult($"{message}:{userId}:uow={hasUow}");
    }
}
