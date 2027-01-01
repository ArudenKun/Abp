using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Localization;
using Volo.Abp.AspNet.Owin;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class OwinRequestLocalizationMiddlewareTests
{
    public OwinRequestLocalizationMiddlewareTests()
    {
        HttpContext.Current = null;
    }

    [Fact]
    public async Task Should_Apply_Culture_From_Accept_Language_And_Restore_Previous_Culture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

            string? cultureName = null;
            string? uiCultureName = null;

            using var host = OwinTestHost.Create(
                configurePipeline: app => app.Run(context =>
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                    uiCultureName = CultureInfo.CurrentUICulture.Name;
                    return Task.CompletedTask;
                })
            );

            await host.InvokeAsync(OwinTestHelper.CreateContext(acceptLanguage: "fr-FR"));

            Assert.Equal("fr", cultureName);
            Assert.Equal("fr", uiCultureName);
            Assert.Equal("de-DE", CultureInfo.CurrentCulture.Name);
            Assert.Equal("de-DE", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Apply_Culture_From_Query_String()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            string? cultureName = null;
            string? uiCultureName = null;

            using var host = OwinTestHost.Create(
                configurePipeline: app => app.Run(context =>
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                    uiCultureName = CultureInfo.CurrentUICulture.Name;
                    return Task.CompletedTask;
                })
            );

            await host.InvokeAsync(OwinTestHelper.CreateContext(
                queryString: AbpAspNetConsts.DefaultCultureNameKey + "=tr"
            ));

            Assert.Equal("tr", cultureName);
            Assert.Equal("tr", uiCultureName);
            Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Apply_Culture_From_Header()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            string? cultureName = null;

            using var host = OwinTestHost.Create(
                configurePipeline: app => app.Run(context =>
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                    return Task.CompletedTask;
                })
            );

            var owinContext = OwinTestHelper.CreateContext();
            owinContext.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "fr";

            await host.InvokeAsync(owinContext);

            Assert.Equal("fr", cultureName);
            Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Restore_Culture_When_Downstream_Throws()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

            using var host = OwinTestHost.Create(
                configurePipeline: app => app.Run(_ =>
                    throw new InvalidOperationException("downstream failure")
                )
            );

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => host.InvokeAsync(OwinTestHelper.CreateContext(acceptLanguage: "fr-FR"))
            );

            Assert.Equal("de-DE", CultureInfo.CurrentCulture.Name);
            Assert.Equal("de-DE", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Apply_Route_Culture_And_Persist_Culture_Cookies()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            string? cultureName = null;
            string? uiCultureName = null;

            using var host = OwinTestHost.Create(
                configureServices: services =>
                {
                    services.Configure<AbpRequestLocalizationOptions>(options =>
                    {
                        options.UseRouteBasedCulture = true;
                    });
                },
                configurePipeline: app => app.Run(context =>
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                    uiCultureName = CultureInfo.CurrentUICulture.Name;
                    return Task.CompletedTask;
                })
            );

            var context = OwinTestHelper.CreateContext(path: "/fr/Home/Index");
            await host.InvokeAsync(context);

            Assert.Equal("fr", cultureName);
            Assert.Equal("fr", uiCultureName);
            var setCookie = context.Response.Headers.Get("Set-Cookie");
            Assert.Contains("Abp.Localization.CultureName=fr", setCookie);
            Assert.Contains(".AspNetCore.Culture=", setCookie);
            Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Persist_Query_String_Culture_Cookie()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            using var host = OwinTestHost.Create(
                configurePipeline: app => app.Run(_ => Task.CompletedTask)
            );

            var context = OwinTestHelper.CreateContext(
                queryString: "culture=fr&ui-culture=tr"
            );
            await host.InvokeAsync(context);

            var setCookie = context.Response.Headers.Get("Set-Cookie");
            Assert.Contains("Abp.Localization.CultureName=fr", setCookie);
            Assert.Contains(".AspNetCore.Culture=", setCookie);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task Should_Not_Change_Culture_When_Disabled()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

            string? cultureName = null;

            using var host = OwinTestHost.Create(
                configureOwinOptions: options => options.EnableRequestLocalization = false,
                configurePipeline: app => app.Run(context =>
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                    return Task.CompletedTask;
                })
            );

            await host.InvokeAsync(OwinTestHelper.CreateContext(acceptLanguage: "fr-FR"));

            Assert.Equal("de-DE", cultureName);
            Assert.Equal("de-DE", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
