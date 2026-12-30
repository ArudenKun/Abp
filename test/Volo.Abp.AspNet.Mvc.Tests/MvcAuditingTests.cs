using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Auditing;
using Volo.Abp.AspNet.Mvc;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcAuditingTests
{
    [Fact]
    public async Task Post_Action_Should_Be_Recorded_In_Audit_Log()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services => services.Replace(
                ServiceDescriptor.Singleton<IAuditingStore>(store)
            )
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST", path: "/MvcTest/Simple"));

        var log = Assert.Single(store.Logs);
        Assert.Equal("POST", log.HttpMethod);
        Assert.Equal("http://localhost/MvcTest/Simple", log.Url);
        Assert.Equal(200, log.HttpStatusCode);
        var action = Assert.Single(log.Actions);
        Assert.Equal(nameof(MvcTestController.Simple), action.MethodName);
        Assert.Contains(typeof(MvcTestController).FullName!, action.ServiceName);
        Assert.True(action.ExecutionDuration >= 0);
    }

    [Fact]
    public async Task Get_Action_Should_Not_Be_Saved_By_Default_But_Should_Be_Saved_When_Enabled()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services => services.Replace(
                ServiceDescriptor.Singleton<IAuditingStore>(store)
            )
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));
        Assert.Empty(store.Logs);

        var auditStore = new RecordingAuditingStore();
        using var auditClient = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IAuditingStore>(auditStore));
                services.Configure<AbpAuditingOptions>(options => options.IsEnabledForGetRequests = true);
            }
        );

        await auditClient.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        var log = Assert.Single(auditStore.Logs);
        Assert.Equal("GET", log.HttpMethod);
        Assert.Single(log.Actions);
    }

    [Fact]
    public async Task DisableAuditing_Attribute_Should_Skip_Action_Audit()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "DisabledAudit",
            configureServices: services => services.Replace(
                ServiceDescriptor.Singleton<IAuditingStore>(store)
            )
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var log = Assert.Single(store.Logs);
        Assert.Empty(log.Actions);
    }

    [Fact]
    public async Task Disabling_Mvc_Auditing_By_Option_Should_Skip_Action_Audit()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IAuditingStore>(store));
                services.Configure<AbpAspNetMvcOptions>(options => options.EnableAuditing = false);
            }
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var log = Assert.Single(store.Logs);
        Assert.Empty(log.Actions);
    }

    [Fact]
    public async Task Child_Action_Should_Not_Be_Audited_By_Default()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services => services.Replace(
                ServiceDescriptor.Singleton<IAuditingStore>(store)
            ),
            isChildAction: true
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var log = Assert.Single(store.Logs);
        Assert.Empty(log.Actions);
    }

    [Fact]
    public async Task Child_Action_Should_Be_Audited_When_Enabled()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Simple",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IAuditingStore>(store));
                services.Configure<AbpAspNetMvcOptions>(
                    options => options.EnableAuditingForChildActions = true
                );
            },
            isChildAction: true
        );

        await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var log = Assert.Single(store.Logs);
        var action = Assert.Single(log.Actions);
        Assert.Equal(nameof(MvcTestController.Simple), action.MethodName);
    }

    [Fact]
    public async Task Exception_Should_Be_Recorded_In_Audit_Log()
    {
        var store = new RecordingAuditingStore();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowJson",
            configureServices: services => services.Replace(
                ServiceDescriptor.Singleton<IAuditingStore>(store)
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);

        var log = Assert.Single(store.Logs);
        var exception = Assert.Single(log.Exceptions);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal("boom-json", exception.Message);
        Assert.Equal(500, log.HttpStatusCode);
        var action = Assert.Single(log.Actions);
        Assert.Equal(nameof(MvcTestController.ThrowJson), action.MethodName);
    }
}
