using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.Auditing;
using Volo.Abp.Tracing;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task Request_Correlation_Id_Should_Flow_Through_Pipeline_And_Response()
    {
        string? observedCorrelationId = null;
        var callbacks = new List<Action>();

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                observedCorrelationId = context
                    .GetAbpRequestServices()
                    .GetRequiredService<ICorrelationIdProvider>()
                    .Get();
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(path: "/test", onSendingHeaders: callbacks);
        context.Request.Headers.Set("X-Correlation-Id", "corr-123");

        await host.InvokeAsync(context);

        Assert.Equal("corr-123", observedCorrelationId);
        Assert.Equal("corr-123", context.Request.Headers.Get("X-Correlation-Id"));
        Assert.NotEmpty(callbacks);
        foreach (var callback in callbacks)
        {
            callback();
        }

        Assert.Equal("corr-123", context.Response.Headers.Get("X-Correlation-Id"));
    }

    [Fact]
    public async Task Missing_Request_Correlation_Id_Should_Be_Generated_And_Added_To_Request_And_Response()
    {
        string? observedCorrelationId = null;
        var callbacks = new List<Action>();

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                observedCorrelationId = context
                    .GetAbpRequestServices()
                    .GetRequiredService<ICorrelationIdProvider>()
                    .Get();
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(path: "/test", onSendingHeaders: callbacks);

        await host.InvokeAsync(context);
        foreach (var callback in callbacks)
        {
            callback();
        }

        Assert.False(string.IsNullOrWhiteSpace(observedCorrelationId));
        Assert.Equal(observedCorrelationId, context.Request.Headers.Get("X-Correlation-Id"));
        Assert.Equal(observedCorrelationId, context.Response.Headers.Get("X-Correlation-Id"));
        Assert.True(Guid.TryParseExact(observedCorrelationId, "N", out _));
    }

    [Fact]
    public async Task Correlation_Id_Header_Name_And_Response_Header_Should_Be_Configurable()
    {
        string? observedCorrelationId = null;
        var callbacks = new List<Action>();

        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpCorrelationIdOptions>(options =>
            {
                options.HttpHeaderName = "X-Request-Id";
                options.SetResponseHeader = false;
            }),
            configurePipeline: app => app.Run(context =>
            {
                observedCorrelationId = context
                    .GetAbpRequestServices()
                    .GetRequiredService<ICorrelationIdProvider>()
                    .Get();
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(path: "/test", onSendingHeaders: callbacks);
        context.Request.Headers.Set("X-Request-Id", "request-42");

        await host.InvokeAsync(context);
        foreach (var callback in callbacks)
        {
            callback();
        }

        Assert.Equal("request-42", observedCorrelationId);
        Assert.Equal("request-42", context.Request.Headers.Get("X-Request-Id"));
        Assert.False(context.Response.Headers.ContainsKey("X-Request-Id"));
    }

    [Fact]
    public async Task Correlation_Id_Should_Be_Available_To_Auditing_Logs()
    {
        var store = new RecordingAuditingStore();
        var callbacks = new List<Action>();

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpAuditingOptions>(options =>
                    options.AlwaysLogSelectors.Add(_ => Task.FromResult(true))
                );
            },
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        var context = OwinTestHelper.CreateContext(
            method: "POST",
            path: "/api/items",
            onSendingHeaders: callbacks
        );
        context.Request.Headers.Set("X-Correlation-Id", "audit-corr");

        await host.InvokeAsync(context);

        var log = Assert.Single(store.Logs);
        Assert.Equal("audit-corr", log.CorrelationId);
    }

    [Fact]
    public async Task Correlation_Id_Middleware_Should_Be_Disabled_By_Owin_Option()
    {
        string? observedCorrelationId = null;
        var callbacks = new List<Action>();

        using var host = OwinTestHost.Create(
            configureOwinOptions: options => options.EnableCorrelationId = false,
            configurePipeline: app => app.Run(context =>
            {
                observedCorrelationId = context
                    .GetAbpRequestServices()
                    .GetRequiredService<ICorrelationIdProvider>()
                    .Get();
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(path: "/test", onSendingHeaders: callbacks);
        context.Request.Headers.Set("X-Correlation-Id", "corr-123");

        await host.InvokeAsync(context);
        foreach (var callback in callbacks)
        {
            callback();
        }

        Assert.Null(observedCorrelationId);
        Assert.False(context.Response.Headers.ContainsKey("X-Correlation-Id"));
    }
}
