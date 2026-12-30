using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.Auditing;
using Volo.Abp.MultiTenancy;
using Volo.Abp.MultiTenancy.ConfigurationStore;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

internal sealed class RecordingAuditingStore : IAuditingStore
{
    private readonly List<AuditLogInfo> _logs = new List<AuditLogInfo>();

    public IReadOnlyList<AuditLogInfo> Logs
    {
        get
        {
            lock (_logs)
            {
                return _logs.ToArray();
            }
        }
    }

    public Task SaveAsync(AuditLogInfo auditInfo)
    {
        lock (_logs)
        {
            _logs.Add(auditInfo);
        }

        return Task.CompletedTask;
    }
}

public class OwinAuditingMiddlewareTests
{
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

    public OwinAuditingMiddlewareTests()
    {
        HttpContext.Current = null;
    }

    [Fact]
    public async Task Post_Request_Should_Create_Auditing_Scope_And_Save_Audit_Log()
    {
        var store = new RecordingAuditingStore();
        var hasScope = false;

        using var host = OwinTestHost.Create(
            configureServices: services => services.AddSingleton<IAuditingStore>(store),
            configurePipeline: app => app.Run(context =>
            {
                hasScope = context.GetAbpRequestServices()
                    .GetRequiredService<IAuditingManager>()
                    .Current != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            host: "localhost",
            path: "/api/items",
            queryString: "x=1",
            remoteIpAddress: "203.0.113.10",
            userAgent: UserAgent,
            responseStatusCode: 201
        ));

        Assert.True(hasScope);
        var log = Assert.Single(store.Logs);
        Assert.Equal("POST", log.HttpMethod);
        Assert.Equal("http://localhost/api/items?x=1", log.Url);
        Assert.Equal("203.0.113.10", log.ClientIpAddress);
        Assert.Equal(UserAgent, log.BrowserInfo);
        Assert.Equal(201, log.HttpStatusCode);
    }

    [Fact]
    public async Task Get_Request_Should_Create_Scope_But_Not_Save_Audit_Log_By_Default()
    {
        var store = new RecordingAuditingStore();
        var hasScope = false;

        using var host = OwinTestHost.Create(
            configureServices: services => services.AddSingleton<IAuditingStore>(store),
            configurePipeline: app => app.Run(context =>
            {
                hasScope = context.GetAbpRequestServices()
                    .GetRequiredService<IAuditingManager>()
                    .Current != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "GET", path: "/api/items"));

        Assert.True(hasScope);
        Assert.Empty(store.Logs);
    }

    [Fact]
    public async Task Get_Request_Should_Save_Audit_Log_When_AlwaysLog_Selector_Matches()
    {
        var store = new RecordingAuditingStore();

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

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "GET", path: "/api/items"));

        var log = Assert.Single(store.Logs);
        Assert.Equal("GET", log.HttpMethod);
    }

    [Fact]
    public async Task Get_Request_Should_Save_Audit_Log_When_IsEnabledForGetRequests_Is_True()
    {
        var store = new RecordingAuditingStore();

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpAuditingOptions>(options => options.IsEnabledForGetRequests = true);
            },
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "GET", path: "/api/items"));

        var log = Assert.Single(store.Logs);
        Assert.Equal("GET", log.HttpMethod);
    }

    [Fact]
    public async Task Exception_Should_Be_Added_To_Audit_Log_And_Rethrown()
    {
        var store = new RecordingAuditingStore();

        using var host = OwinTestHost.Create(
            configureServices: services => services.AddSingleton<IAuditingStore>(store),
            configurePipeline: app => app.Run(_ =>
                throw new InvalidOperationException("boom")
            )
        );

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.InvokeAsync(OwinTestHelper.CreateContext(method: "GET", path: "/api/error"))
        );

        Assert.Equal("boom", exception.Message);
        var log = Assert.Single(store.Logs);
        Assert.Contains(log.Exceptions, ex => ReferenceEquals(ex, exception));
        Assert.Equal(500, log.HttpStatusCode);
    }

    [Fact]
    public async Task Ignored_Url_Should_Skip_Auditing_Middleware()
    {
        var store = new RecordingAuditingStore();
        var hasScope = true;

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpAspNetAuditingOptions>(options => options.IgnoredUrls.Add("/health"));
            },
            configurePipeline: app => app.Run(context =>
            {
                hasScope = context.GetAbpRequestServices()
                    .GetRequiredService<IAuditingManager>()
                    .Current != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/health/check"));
        Assert.False(hasScope);
        Assert.Empty(store.Logs);

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/health"));
        Assert.True(hasScope);
        var log = Assert.Single(store.Logs);
        Assert.Equal("http://localhost/api/health", log.Url);
    }

    [Fact]
    public async Task Auditing_Globally_Disabled_Should_Skip_Middleware()
    {
        var store = new RecordingAuditingStore();
        var hasScope = true;

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpAuditingOptions>(options => options.IsEnabled = false);
            },
            configurePipeline: app => app.Run(context =>
            {
                hasScope = context.GetAbpRequestServices()
                    .GetRequiredService<IAuditingManager>()
                    .Current != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/items"));

        Assert.False(hasScope);
        Assert.Empty(store.Logs);
    }

    [Fact]
    public async Task Auditing_Disabled_By_Owin_Option_Should_Skip_Middleware()
    {
        var store = new RecordingAuditingStore();
        var hasScope = true;

        using var host = OwinTestHost.Create(
            configureServices: services => services.AddSingleton<IAuditingStore>(store),
            configureOwinOptions: options => options.EnableAuditing = false,
            configurePipeline: app => app.Run(context =>
            {
                hasScope = context.GetAbpRequestServices()
                    .GetRequiredService<IAuditingManager>()
                    .Current != null;
                return Task.CompletedTask;
            })
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/items"));

        Assert.False(hasScope);
        Assert.Empty(store.Logs);
    }

    [Fact]
    public async Task Anonymous_User_Should_Not_Be_Saved_When_Disabled_For_Anonymous_Users()
    {
        var store = new RecordingAuditingStore();

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpAuditingOptions>(options => options.IsEnabledForAnonymousUsers = false);
            },
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        await host.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/api/anonymous"));
        Assert.Empty(store.Logs);

        var userId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "alice")
            },
            "TestAuthType"
        ));

        await host.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            path: "/api/authenticated",
            user: principal
        ));

        var log = Assert.Single(store.Logs);
        Assert.Equal("http://localhost/api/authenticated", log.Url);
        Assert.Equal(userId, log.UserId);
        Assert.Equal("alice", log.UserName);
    }

    [Fact]
    public async Task Audit_Log_Should_Contain_Resolved_Tenant()
    {
        var store = new RecordingAuditingStore();
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        using var host = OwinTestHost.Create(
            configureServices: services =>
            {
                services.AddSingleton<IAuditingStore>(store);
                services.Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
                services.Configure<AbpDefaultTenantStoreOptions>(options =>
                {
                    options.Tenants = new[]
                    {
                        new TenantConfiguration(tenantId, "acme")
                        {
                            NormalizedName = "ACME"
                        }
                    };
                });
            },
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        var owinContext = OwinTestHelper.CreateContext(method: "POST", path: "/api/tenant");
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        await host.InvokeAsync(owinContext);

        var log = Assert.Single(store.Logs);
        Assert.Equal(tenantId, log.TenantId);
        Assert.Equal("acme", log.TenantName);
    }
}
