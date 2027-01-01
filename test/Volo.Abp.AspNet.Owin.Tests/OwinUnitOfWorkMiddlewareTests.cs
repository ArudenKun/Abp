using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class OwinUnitOfWorkMiddlewareTests
{
    public OwinUnitOfWorkMiddlewareTests()
    {
        HttpContext.Current = null;
    }

    [Fact]
    public async Task Request_Should_Get_A_Reserved_Unit_Of_Work_That_Is_Completed_And_Disposed()
    {
        IUnitOfWork? observed = null;

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                observed = context.GetAbpRequestServices()
                    .GetRequiredService<IUnitOfWorkAccessor>()
                    .UnitOfWork;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/items"));

        Assert.NotNull(observed);
        Assert.True(observed!.IsReserved);
        Assert.Equal(UnitOfWork.UnitOfWorkReservationName, observed.ReservationName);
        Assert.True(observed.IsCompleted);
        Assert.True(observed.IsDisposed);

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        Assert.Null(scope.ServiceProvider.GetRequiredService<IUnitOfWorkAccessor>().UnitOfWork);
    }

    [Fact]
    public async Task Exception_Should_Leave_Unit_Of_Work_Not_Completed_And_Disposed()
    {
        IUnitOfWork? observed = null;
        Exception? thrown = null;

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                observed = context.GetAbpRequestServices()
                    .GetRequiredService<IUnitOfWorkAccessor>()
                    .UnitOfWork;
                thrown = new InvalidOperationException("boom");
                throw thrown;
            })
        );

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/error"))
        );

        Assert.Same(thrown, exception);
        Assert.NotNull(observed);
        Assert.False(observed!.IsCompleted);
        Assert.True(observed.IsDisposed);
    }

    [Fact]
    public async Task Ignored_Url_Should_Skip_Middleware()
    {
        var hasCurrentUnitOfWork = true;

        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetUnitOfWorkOptions>(
                options => options.IgnoredUrls.Add("/health")
            ),
            configurePipeline: app => app.Run(context =>
            {
                hasCurrentUnitOfWork = context.GetAbpRequestServices()
                    .GetRequiredService<IUnitOfWorkAccessor>()
                    .UnitOfWork != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/health/check"));
        Assert.False(hasCurrentUnitOfWork);

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/health"));
        Assert.True(hasCurrentUnitOfWork);
    }

    [Fact]
    public async Task Middleware_Should_Be_Skipped_When_Disabled_By_Owin_Option()
    {
        var hasCurrentUnitOfWork = true;

        using var host = OwinTestHost.Create(
            configureOwinOptions: options => options.EnableUnitOfWork = false,
            configurePipeline: app => app.Run(context =>
            {
                hasCurrentUnitOfWork = context.GetAbpRequestServices()
                    .GetRequiredService<IUnitOfWorkAccessor>()
                    .UnitOfWork != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/items"));

        Assert.False(hasCurrentUnitOfWork);
    }

    [Fact]
    public async Task Unit_Of_Work_Should_Be_Completed_When_Response_Starts_If_Configured()
    {
        var callbacks = new List<Action>();
        IUnitOfWork? observed = null;
        var completedAtResponseStart = false;

        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetUnitOfWorkOptions>(
                options => options.CompleteUnitOfWorkOnResponseStarting = true
            ),
            configureOwinOptions: options => options.EnableCorrelationId = false,
            configurePipeline: app => app.Run(context =>
            {
                var requestServices = context.GetAbpRequestServices();
                var unitOfWorkManager = requestServices.GetRequiredService<IUnitOfWorkManager>();

                observed = requestServices.GetRequiredService<IUnitOfWorkAccessor>().UnitOfWork;

                Assert.NotNull(observed);
                Assert.False(observed!.IsCompleted);

                // Simulate a unit of work interceptor beginning the reserved request unit of work.
                Assert.True(unitOfWorkManager.TryBeginReserved(
                    UnitOfWork.UnitOfWorkReservationName,
                    new AbpUnitOfWorkOptions()
                ));
                Assert.Same(observed, unitOfWorkManager.Current);

                var callback = Assert.Single(callbacks);
                callback();

                completedAtResponseStart = observed.IsCompleted;
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(method: "POST", onSendingHeaders: callbacks);

        await host.InvokeAsync(context);

        Assert.True(completedAtResponseStart);
        Assert.NotNull(observed);
        Assert.True(observed!.IsCompleted);
        Assert.True(observed.IsDisposed);
        Assert.Single(callbacks);

        // The callback should be a no-op if invoked again after the request completed.
        callbacks[0]();
    }

    [Fact]
    public async Task Complete_On_Response_Starting_Urls_Should_Only_Affect_Matching_Paths()
    {
        var matchingCallbacks = new List<Action>();
        var nonMatchingCallbacks = new List<Action>();
        IUnitOfWork? firstUnitOfWork = null;
        IUnitOfWork? firstObservedUnitOfWork = null;
        var matchingCompletedAtResponseStart = false;

        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetUnitOfWorkOptions>(
                options => options.CompleteUnitOfWorkOnResponseStartingUrls.Add("/connect")
            ),
            configureOwinOptions: options => options.EnableCorrelationId = false,
            configurePipeline: app => app.Run(context =>
            {
                var requestServices = context.GetAbpRequestServices();
                var unitOfWorkManager = requestServices.GetRequiredService<IUnitOfWorkManager>();

                firstObservedUnitOfWork = requestServices
                    .GetRequiredService<IUnitOfWorkAccessor>()
                    .UnitOfWork;

                Assert.NotNull(firstObservedUnitOfWork);

                // Simulate a unit of work interceptor beginning the reserved request unit of work.
                Assert.True(unitOfWorkManager.TryBeginReserved(
                    UnitOfWork.UnitOfWorkReservationName,
                    new AbpUnitOfWorkOptions()
                ));

                if (context.Request.Path.Value == "/connect/token")
                {
                    firstUnitOfWork = firstObservedUnitOfWork;
                    var callback = Assert.Single(matchingCallbacks);
                    callback();
                    matchingCompletedAtResponseStart = firstObservedUnitOfWork!.IsCompleted;
                }
                else
                {
                    Assert.Empty(nonMatchingCallbacks);
                    Assert.False(firstObservedUnitOfWork!.IsCompleted);
                }

                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            path: "/connect/token",
            onSendingHeaders: matchingCallbacks
        ));

        Assert.True(matchingCompletedAtResponseStart);
        Assert.NotNull(firstUnitOfWork);
        Assert.True(firstUnitOfWork!.IsCompleted);
        Assert.True(firstUnitOfWork.IsDisposed);

        await host.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            path: "/api/other",
            onSendingHeaders: nonMatchingCallbacks
        ));

        Assert.Empty(nonMatchingCallbacks);
        Assert.NotNull(firstObservedUnitOfWork);
        Assert.NotSame(firstUnitOfWork, firstObservedUnitOfWork);
        Assert.True(firstObservedUnitOfWork!.IsCompleted);
        Assert.True(firstObservedUnitOfWork.IsDisposed);
    }
}
