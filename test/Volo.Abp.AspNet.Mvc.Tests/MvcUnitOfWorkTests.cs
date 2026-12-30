using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcUnitOfWorkTests
{
    private const string ReservationName = UnitOfWork.UnitOfWorkReservationName;

    [Fact]
    public async Task Get_Action_Should_Use_Reserved_Non_Transactional_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create("MvcTest", "ContextProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
        Assert.True(client.State.HasCurrentUnitOfWork);
        Assert.False(client.State.UnitOfWorkOptionsNull);
        Assert.Equal(ReservationName, client.State.UnitOfWorkReservationName);
        Assert.False(client.State.UnitOfWorkTransactional);
        Assert.NotNull(client.State.CapturedUnitOfWork);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Post_Action_Should_Use_Reserved_Transactional_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create("MvcTest", "ContextProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(ReservationName, client.State.UnitOfWorkReservationName);
        Assert.True(client.State.UnitOfWorkTransactional);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task UnitOfWork_Attribute_Should_Override_Get_Transactional_Default()
    {
        using var client = MvcTestClient.Create("MvcTest", "UowTransactionalProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Equal(ReservationName, client.State.UnitOfWorkReservationName);
        Assert.True(client.State.UnitOfWorkTransactional);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
    }

    [Fact]
    public async Task UnitOfWork_Disabled_Attribute_Should_Skip_Action_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create("MvcTest", "UowDisabledProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("uow-disabled", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        // The reserved unit of work stays uninitialized (and is skipped by IUnitOfWorkManager.Current).
        Assert.False(client.State.HasCurrentUnitOfWork);
        Assert.Null(client.State.CapturedUnitOfWork);
    }

    [Fact]
    public async Task Mvc_UnitOfWork_Can_Be_Disabled_By_Option()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ContextProbe",
            configureServices: services => services.Configure<AbpAspNetMvcOptions>(
                options => options.EnableUnitOfWork = false
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.True(client.State.ActionExecuted);
        // The OWIN middleware only reserves the unit of work; without the MVC filter it is never begun.
        Assert.False(client.State.HasCurrentUnitOfWork);
        Assert.Null(client.State.CapturedUnitOfWork);
    }

    [Fact]
    public async Task Without_Owin_UnitOfWork_Middleware_Filter_Should_Begin_And_Complete_Own_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ContextProbe",
            configureOwinOptions: options => options.EnableUnitOfWork = false
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.True(client.State.HasCurrentUnitOfWork);
        Assert.False(client.State.UnitOfWorkOptionsNull);
        Assert.Null(client.State.UnitOfWorkReservationName);
        Assert.True(client.State.UnitOfWorkTransactional);
        Assert.NotNull(client.State.CapturedUnitOfWork);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Without_Owin_UnitOfWork_Middleware_Get_Should_Begin_Non_Transactional_Own_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ContextProbe",
            configureOwinOptions: options => options.EnableUnitOfWork = false
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Null(client.State.UnitOfWorkReservationName);
        Assert.False(client.State.UnitOfWorkTransactional);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Async_Action_Should_See_Reserved_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create("MvcTest", "AsyncContextProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
        Assert.True(client.State.HasCurrentUnitOfWork);
        Assert.Equal(ReservationName, client.State.UnitOfWorkReservationName);
        Assert.True(client.State.UnitOfWorkTransactional);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Async_Action_Without_Owin_Unit_Of_Work_Middleware_Should_Use_Own_Unit_Of_Work()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "AsyncContextProbe",
            configureOwinOptions: options => options.EnableUnitOfWork = false
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
        Assert.True(client.State.HasCurrentUnitOfWork);
        Assert.Null(client.State.UnitOfWorkReservationName);
        Assert.True(client.State.UnitOfWorkTransactional);
        Assert.True(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Child_Action_Should_Skip_Unit_Of_Work_Filter()
    {
        using var client = MvcTestClient.Create("MvcTest", "ContextProbe", isChildAction: true);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
        Assert.False(client.State.HasCurrentUnitOfWork);
    }

    [Fact]
    public async Task Exception_With_Reserved_Unit_Of_Work_Should_Rollback_And_Dispose()
    {
        using var client = MvcTestClient.Create("MvcTest", "ThrowUow");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Equal(ReservationName, client.State.UnitOfWorkReservationName);
        Assert.NotNull(client.State.CapturedUnitOfWork);
        Assert.False(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Exception_With_Own_Unit_Of_Work_Should_Rollback_And_Dispose()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowUow",
            configureOwinOptions: options => options.EnableUnitOfWork = false
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Null(client.State.UnitOfWorkReservationName);
        Assert.NotNull(client.State.CapturedUnitOfWork);
        Assert.False(client.State.CapturedUnitOfWork!.IsCompleted);
        Assert.True(client.State.CapturedUnitOfWork.IsDisposed);
    }
}
