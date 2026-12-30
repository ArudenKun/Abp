using System;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.WebClientInfo;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class OwinWebClientInfoProviderTests
{
    private const string WindowsChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

    [Fact]
    public void Should_Return_Null_Values_When_There_Is_No_Request()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();

        Assert.Null(provider.BrowserInfo);
        Assert.Null(provider.DeviceInfo);
        Assert.Null(provider.ClientIpAddress);
    }

    [Fact]
    public void Should_Read_Browser_And_Client_Ip_From_Owin_Request()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();
        var owinContext = OwinTestHelper.CreateContext(
            userAgent: WindowsChromeUserAgent,
            remoteIpAddress: "203.0.113.10"
        );
        owinContext.Request.Headers["X-Forwarded-For"] = "198.51.100.23, 10.0.0.1";

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal(WindowsChromeUserAgent, provider.BrowserInfo);
            Assert.Equal("Windows Chrome", provider.DeviceInfo);
            Assert.Equal("203.0.113.10", provider.ClientIpAddress);
        }
    }

    [Fact]
    public void Should_Use_First_X_Forwarded_For_Address_When_Enabled()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpAspNetClientInfoOptions>(options =>
            {
                options.UseXForwardedForHeader = true;
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();
        var owinContext = OwinTestHelper.CreateContext(remoteIpAddress: "203.0.113.10");
        owinContext.Request.Headers["X-Forwarded-For"] = "198.51.100.23, 10.0.0.1";

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal("198.51.100.23", provider.ClientIpAddress);
        }
    }

    [Theory]
    [InlineData("not-an-ip", "203.0.113.10")]
    [InlineData("198.51.100.23:5555, 10.0.0.1", "198.51.100.23")]
    [InlineData("", "203.0.113.10")]
    public void Should_Fall_Back_To_Remote_Address_When_Forwarded_Header_Is_Invalid(string forwardedFor, string expected)
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpAspNetClientInfoOptions>(options =>
            {
                options.UseXForwardedForHeader = true;
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();
        var owinContext = OwinTestHelper.CreateContext(remoteIpAddress: "203.0.113.10");
        owinContext.Request.Headers["X-Forwarded-For"] = forwardedFor;

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal(expected, provider.ClientIpAddress);
        }
    }

    [Fact]
    public void Should_Normalize_Ipv6_Forwarded_Address()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpAspNetClientInfoOptions>(options =>
            {
                options.UseXForwardedForHeader = true;
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers["X-Forwarded-For"] = "[2001:db8::1]:8080";

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal("2001:db8::1", provider.ClientIpAddress);
        }
    }

    [Theory]
    [InlineData(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 Edg/120.0.0.0",
        "Windows Edge")]
    [InlineData(
        "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36",
        "Android Chrome")]
    [InlineData(
        "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1",
        "iOS Safari")]
    [InlineData(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 OPR/106.0.0.0",
        "Windows Opera")]
    [InlineData(
        "Mozilla/5.0 (X11; Linux x86_64; rv:121.0) Gecko/20100101 Firefox/121.0",
        "Linux Firefox")]
    [InlineData(
        "Mozilla/5.0 (Windows NT 10.0; WOW64; Trident/7.0; rv:11.0) like Gecko",
        "Windows Internet Explorer")]
    [InlineData("curl/8.0", null)]
    public void Should_Parse_Device_Info(string userAgent, string? expected)
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<IWebClientInfoProvider>();
        var owinContext = OwinTestHelper.CreateContext(userAgent: userAgent);

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal(expected, provider.DeviceInfo);
        }
    }
}
