using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Security;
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

    private sealed class ThrowingHeadersDictionary : IDictionary<string, string[]>
    {
        public string[] this[string key]
        {
            get => throw new KeyNotFoundException();
            set => throw new HttpException(
                "Server cannot append header after HTTP headers have been sent."
            );
        }

        public ICollection<string> Keys => Array.Empty<string>();

        public ICollection<string[]> Values => Array.Empty<string[]>();

        public int Count => 0;

        public bool IsReadOnly => false;

        public void Add(string key, string[] value) => throw new NotSupportedException();

        public void Add(KeyValuePair<string, string[]> item) => throw new NotSupportedException();

        public void Clear()
        {
        }

        public bool Contains(KeyValuePair<string, string[]> item) => false;

        public bool ContainsKey(string key) => false;

        public void CopyTo(KeyValuePair<string, string[]>[] array, int arrayIndex)
        {
        }

        public IEnumerator<KeyValuePair<string, string[]>> GetEnumerator()
        {
            yield break;
        }

        public bool Remove(string key) => false;

        public bool Remove(KeyValuePair<string, string[]> item) => false;

        public bool TryGetValue(string key, out string[] value)
        {
            value = null!;
            return false;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public async Task Correlation_Id_Header_Should_Not_Throw_When_Response_Headers_Were_Already_Sent()
    {
        var callbacks = new List<Action>();
        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetSecurityOptions>(
                options => options.EnableSecurityHeaders = false
            ),
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        var context = OwinTestHelper.CreateContext(path: "/test", onSendingHeaders: callbacks);
        context.Request.Headers.Set("X-Correlation-Id", "corr-sent");
        context.Environment["owin.ResponseHeaders"] = new ThrowingHeadersDictionary();

        await host.InvokeAsync(context);

        Assert.NotEmpty(callbacks);
        foreach (var callback in callbacks)
        {
            callback();
        }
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
