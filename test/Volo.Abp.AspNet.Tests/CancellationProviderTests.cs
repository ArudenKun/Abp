using System.Threading;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Threading;
using Volo.Abp.Threading;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class CancellationProviderTests
{
    [Fact]
    public void Module_Should_Use_Owin_Cancellation_Token_Provider()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var provider = app.ServiceProvider.GetRequiredService<ICancellationTokenProvider>();

        Assert.IsType<OwinCancellationTokenProvider>(provider);
    }

    [Fact]
    public void Should_Return_Token_From_Current_Owin_Request()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        using var source = new CancellationTokenSource();
        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<ICancellationTokenProvider>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.CallCancelled = source.Token;

        using (contextAccessor.Change(owinContext))
        {
            Assert.Equal(source.Token, provider.Token);

            source.Cancel();
            Assert.True(provider.Token.IsCancellationRequested);
        }
    }

    [Fact]
    public void Should_Use_Ambient_Override_And_Restore_Request_Token()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        using var requestSource = new CancellationTokenSource();
        using var overrideSource = new CancellationTokenSource();
        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var provider = app.ServiceProvider.GetRequiredService<ICancellationTokenProvider>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.CallCancelled = requestSource.Token;

        using (contextAccessor.Change(owinContext))
        {
            using (provider.Use(overrideSource.Token))
            {
                Assert.Equal(overrideSource.Token, provider.Token);
            }

            Assert.Equal(requestSource.Token, provider.Token);
        }
    }

    [Fact]
    public void Should_Return_None_When_There_Is_No_Request()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var provider = app.ServiceProvider.GetRequiredService<ICancellationTokenProvider>();

        Assert.Equal(CancellationToken.None, provider.Token);
    }
}
