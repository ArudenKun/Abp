using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Owin;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class SerilogMiddlewareTests
{
    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new List<LogEvent>();

        public void Emit(LogEvent logEvent)
        {
            Events.Add(logEvent);
        }
    }

    [Fact]
    public async Task Serilog_Enrichers_Should_Add_Request_Context_Properties()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            var user = CreatePrincipal(userId.ToString(), "client-42");
            using var host = OwinTestHost.Create(
                configurePipeline: app =>
                {
                    app.Use(async (context, next) =>
                    {
                        using (context
                            .GetAbpRequestServices()
                            .GetRequiredService<ICurrentTenant>()
                            .Change(tenantId))
                        {
                            await next();
                        }
                    });

                    app.UseAbpSerilogEnrichers();

                    app.Run(_ =>
                    {
                        Log.Information("enriched event");
                        return Task.CompletedTask;
                    });
                }
            );

            var callbacks = new List<Action>();
            var context = OwinTestHelper.CreateContext(
                user: user,
                onSendingHeaders: callbacks
            );
            context.Request.Headers.Set("X-Correlation-Id", "corr-123");

            await host.InvokeAsync(context);

            var logEvent = Assert.Single(sink.Events);
            Assert.Equal("enriched event", logEvent.RenderMessage());
            Assert.Contains(tenantId.ToString(), logEvent.Properties["TenantId"].ToString());
            Assert.Contains(userId.ToString(), logEvent.Properties["UserId"].ToString());
            Assert.Contains("client-42", logEvent.Properties["ClientId"].ToString());
            Assert.Contains("corr-123", logEvent.Properties["CorrelationId"].ToString());
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public async Task Serilog_Enrichers_Should_Respect_Configured_Property_Names()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            var user = CreatePrincipal(userId.ToString(), "client-77");
            using var host = OwinTestHost.Create(
                configureServices: services => services.Configure<AbpAspNetCoreSerilogOptions>(
                    options =>
                    {
                        options.EnricherPropertyNames.TenantId = "tenant_id";
                        options.EnricherPropertyNames.UserId = "user_id";
                        options.EnricherPropertyNames.ClientId = "client_id";
                        options.EnricherPropertyNames.CorrelationId = "correlation_id";
                    }
                ),
                configurePipeline: app =>
                {
                    app.Use(async (context, next) =>
                    {
                        using (context
                            .GetAbpRequestServices()
                            .GetRequiredService<ICurrentTenant>()
                            .Change(tenantId))
                        {
                            await next();
                        }
                    });

                    app.UseAbpSerilogEnrichers();

                    app.Run(_ =>
                    {
                        Log.Information("custom names");
                        return Task.CompletedTask;
                    });
                }
            );

            var context = OwinTestHelper.CreateContext(user: user);
            context.Request.Headers.Set("X-Correlation-Id", "corr-777");

            await host.InvokeAsync(context);

            var logEvent = Assert.Single(sink.Events);
            Assert.Contains(tenantId.ToString(), logEvent.Properties["tenant_id"].ToString());
            Assert.Contains(userId.ToString(), logEvent.Properties["user_id"].ToString());
            Assert.Contains("client-77", logEvent.Properties["client_id"].ToString());
            Assert.Contains("corr-777", logEvent.Properties["correlation_id"].ToString());
            Assert.False(logEvent.Properties.ContainsKey("TenantId"));
            Assert.False(logEvent.Properties.ContainsKey("UserId"));
            Assert.False(logEvent.Properties.ContainsKey("ClientId"));
            Assert.False(logEvent.Properties.ContainsKey("CorrelationId"));
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public async Task Serilog_Enrichers_Should_Only_Add_Available_Properties()
    {
        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            using var host = OwinTestHost.Create(
                configurePipeline: app =>
                {
                    app.UseAbpSerilogEnrichers();
                    app.Run(_ =>
                    {
                        Log.Information("anonymous event");
                        return Task.CompletedTask;
                    });
                }
            );

            var context = OwinTestHelper.CreateContext();
            await host.InvokeAsync(context);

            var logEvent = Assert.Single(sink.Events);
            Assert.False(logEvent.Properties.ContainsKey("TenantId"));
            Assert.False(logEvent.Properties.ContainsKey("UserId"));
            Assert.False(logEvent.Properties.ContainsKey("ClientId"));
            Assert.True(logEvent.Properties.ContainsKey("CorrelationId"));
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public async Task Serilog_Enrichers_Should_Add_Partial_Context_Without_Blank_Client()
    {
        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            var userId = Guid.NewGuid();
            var user = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(AbpClaimTypes.UserId, userId.ToString()),
                        new Claim(AbpClaimTypes.ClientId, "   ")
                    },
                    "Test"
                )
            );

            using var host = OwinTestHost.Create(configurePipeline: app =>
            {
                app.UseAbpSerilogEnrichers();
                app.Run(_ =>
                {
                    Log.Information("partial event");
                    return Task.CompletedTask;
                });
            });

            await host.InvokeAsync(OwinTestHelper.CreateContext(user: user));

            var logEvent = Assert.Single(sink.Events);
            Assert.Contains(userId.ToString(), logEvent.Properties["UserId"].ToString());
            Assert.False(logEvent.Properties.ContainsKey("TenantId"));
            Assert.False(logEvent.Properties.ContainsKey("ClientId"));
            Assert.True(logEvent.Properties.ContainsKey("CorrelationId"));
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public async Task Serilog_Enrichers_Should_Dispose_Log_Context_When_Request_Throws()
    {
        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            var user = CreatePrincipal(Guid.NewGuid().ToString(), "client-42");
            using var host = OwinTestHost.Create(configurePipeline: app =>
            {
                app.UseAbpSerilogEnrichers();
                app.Run(_ => throw new InvalidOperationException("boom"));
            });

            var context = OwinTestHelper.CreateContext(user: user);
            context.Request.Headers.Set("X-Correlation-Id", "corr-error");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => host.InvokeAsync(context)
            );
            Assert.Equal("boom", exception.Message);

            Log.Information("outside request");
            var logEvent = Assert.Single(sink.Events);
            Assert.Equal("outside request", logEvent.RenderMessage());
            Assert.False(logEvent.Properties.ContainsKey("TenantId"));
            Assert.False(logEvent.Properties.ContainsKey("UserId"));
            Assert.False(logEvent.Properties.ContainsKey("ClientId"));
            Assert.False(logEvent.Properties.ContainsKey("CorrelationId"));
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public void Module_Should_Register_Transient_Serilog_Middleware()
    {
        using var host = OwinTestHost.Create();
        var services = host.Bootstrapper.ServiceProvider;

        var first = services.GetRequiredService<AbpSerilogMiddleware>();
        var second = services.GetRequiredService<AbpSerilogMiddleware>();

        Assert.IsType<AbpSerilogMiddleware>(first);
        Assert.NotSame(first, second);
    }

    [Fact]
    public void UseAbpSerilogEnrichers_Should_Validate_AppBuilder()
    {
        Assert.Throws<ArgumentNullException>(() =>
            AbpSerilogApplicationBuilderExtensions.UseAbpSerilogEnrichers(null!)
        );
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, string clientId)
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, userId),
                    new Claim(AbpClaimTypes.ClientId, clientId),
                },
                "Test"
            )
        );
    }
}
