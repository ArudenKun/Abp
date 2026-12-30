using System;
using System.Linq;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Auditing;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Auditing;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class OwinAuditLogContributorTests
{
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

    private static OwinAuditLogContributor GetContributor(IAbpApplicationWithInternalServiceProvider app)
    {
        return app.ServiceProvider
            .GetRequiredService<IOptions<AbpAuditingOptions>>()
            .Value
            .Contributors
            .OfType<OwinAuditLogContributor>()
            .Single();
    }

    [Fact]
    public void Should_Contribute_Request_Information()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contributor = GetContributor(app);
        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var owinContext = OwinTestHelper.CreateContext(
            method: "POST",
            host: "localhost:8080",
            path: "/api/test",
            queryString: "q=1",
            remoteIpAddress: "203.0.113.10",
            responseStatusCode: 201,
            userAgent: UserAgent
        );

        using (contextAccessor.Change(owinContext))
        {
            var auditInfo = new AuditLogInfo();
            var context = new AuditLogContributionContext(app.ServiceProvider, auditInfo);

            contributor.PreContribute(context);

            Assert.Equal("POST", auditInfo.HttpMethod);
            Assert.Equal("http://localhost:8080/api/test?q=1", auditInfo.Url);
            Assert.Equal("203.0.113.10", auditInfo.ClientIpAddress);
            Assert.Equal(UserAgent, auditInfo.BrowserInfo);

            contributor.PostContribute(context);

            Assert.Equal(201, auditInfo.HttpStatusCode);
        }
    }

    [Fact]
    public void Should_Not_Override_Existing_Audit_Info()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contributor = GetContributor(app);
        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var owinContext = OwinTestHelper.CreateContext(
            method: "POST",
            path: "/api/test",
            remoteIpAddress: "203.0.113.10",
            responseStatusCode: 201,
            userAgent: UserAgent
        );

        using (contextAccessor.Change(owinContext))
        {
            var auditInfo = new AuditLogInfo
            {
                HttpMethod = "CUSTOM",
                Url = "custom-url",
                ClientIpAddress = "1.2.3.4",
                BrowserInfo = "custom-browser",
                HttpStatusCode = 299
            };
            var context = new AuditLogContributionContext(app.ServiceProvider, auditInfo);

            contributor.PreContribute(context);
            contributor.PostContribute(context);

            Assert.Equal("CUSTOM", auditInfo.HttpMethod);
            Assert.Equal("custom-url", auditInfo.Url);
            Assert.Equal("1.2.3.4", auditInfo.ClientIpAddress);
            Assert.Equal("custom-browser", auditInfo.BrowserInfo);
            Assert.Equal(299, auditInfo.HttpStatusCode);
        }
    }

    [Fact]
    public void Should_Use_Exception_Status_Code_When_Post_Contributing()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contributor = GetContributor(app);
        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var owinContext = OwinTestHelper.CreateContext(responseStatusCode: 200);

        using (contextAccessor.Change(owinContext))
        {
            var auditInfo = new AuditLogInfo();
            auditInfo.Exceptions.Add(new AbpValidationException("invalid"));
            var context = new AuditLogContributionContext(app.ServiceProvider, auditInfo);

            contributor.PostContribute(context);

            Assert.Equal(400, auditInfo.HttpStatusCode);
        }
    }

    [Fact]
    public void Should_Do_Nothing_When_There_Is_No_Owin_Context()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contributor = GetContributor(app);
        var auditInfo = new AuditLogInfo();
        var context = new AuditLogContributionContext(app.ServiceProvider, auditInfo);

        contributor.PreContribute(context);
        contributor.PostContribute(context);

        Assert.Null(auditInfo.HttpMethod);
        Assert.Null(auditInfo.Url);
        Assert.Null(auditInfo.ClientIpAddress);
        Assert.Null(auditInfo.BrowserInfo);
        Assert.Null(auditInfo.HttpStatusCode);
    }
}
