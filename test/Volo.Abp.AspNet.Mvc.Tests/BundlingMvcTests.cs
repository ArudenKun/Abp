using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Moq;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class BundlingMvcTests
{
    [Fact]
    public void Html_Helpers_Should_Not_Bundle_Or_Cache_Bust_Content_Assets_In_None_Mode()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("TestScripts", bundle => bundle.AddFiles(
                    "~/Content/app.js",
                    "~/Content/second.js"
                ));
                options.StyleBundles.Add("TestStyles", bundle => bundle.AddFiles(
                    "~/Content/app.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/app.js"] = "var app = true;",
                ["Content/second.js"] = "var second = true;",
                ["Content/app.css"] = "body { color: red; }",
                ["Views/Test/Index.cshtml.js"] = "var index = true;"
            }
        );

        using var scope = environment.CreateScope();
        var requestContext = CreateRequestContext(scope.ServiceProvider);
        var html = CreateHtmlHelper(requestContext);
        var url = new UrlHelper(requestContext, new RouteCollection());

        var scripts = html.AbpScriptBundle("TestScripts").ToHtmlString();
        Assert.Contains("<script src=\"/Content/app.js\"></script>", scripts);
        Assert.Contains("<script src=\"/Content/second.js\"></script>", scripts);
        Assert.DoesNotContain("?v=", scripts);
        Assert.DoesNotContain("__bundles", scripts);

        var styles = html.AbpStyleBundle("TestStyles").ToHtmlString();
        Assert.Contains("href=\"/Content/app.css\"", styles);
        Assert.Contains("rel=\"stylesheet\"", styles);
        Assert.DoesNotContain("?v=", styles);
        Assert.DoesNotContain("__bundles", styles);

        var contentScript = html.AbpScript("~/Content/app.js").ToHtmlString();
        Assert.Contains("src=\"/Content/app.js\"", contentScript);
        Assert.DoesNotContain("?v=", contentScript);

        var viewScript = html.AbpScript("~/Views/Test/Index.cshtml.js").ToHtmlString();
        Assert.Contains("src=\"/Views/Test/Index.cshtml.js?v=0\"", viewScript);

        Assert.Equal("/Content/app.js", url.AbpScriptUrl("~/Content/app.js"));
        Assert.Equal(
            "/Views/Test/Index.cshtml.js?v=0",
            url.AbpScriptUrl("~/Views/Test/Index.cshtml.js")
        );
    }

    [Fact]
    public void Html_Helpers_Should_Emit_Bundle_Urls_And_Store_Content_In_Bundle_Mode()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.DeferScriptsByDefault = true;
                options.ScriptBundles.Add("TestScripts", bundle => bundle.AddFiles(
                    "~/Content/app.js"
                ));
                options.StyleBundles.Add("TestStyles", bundle => bundle.AddFiles(
                    "~/Content/app.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/app.js"] = "var app = true;",
                ["Content/app.css"] = "body { color: red; }",
                ["Views/Test/Index.cshtml.js"] = "var index = true;",
                ["Views/Test/Modal.cshtml.js"] = "var modal = true;"
            }
        );

        using var scope = environment.CreateScope();
        var requestContext = CreateRequestContext(scope.ServiceProvider);
        var html = CreateHtmlHelper(requestContext);
        var url = new UrlHelper(requestContext, new RouteCollection());

        var scripts = html.AbpScriptBundle("TestScripts", new { id = "app-scripts" }).ToHtmlString();
        var scriptMatch = System.Text.RegularExpressions.Regex.Match(
            scripts,
            "<script[^>]*\\ssrc=\"(?<url>[^\"]+)\""
        );
        Assert.True(scriptMatch.Success, scripts);
        var scriptUrl = scriptMatch.Groups["url"].Value;
        Assert.StartsWith("/__bundles/TestScripts.", scriptUrl);
        Assert.EndsWith(".js", scriptUrl);
        Assert.Contains("defer=\"defer\"", scripts);
        Assert.Contains("id=\"app-scripts\"", scripts);

        Assert.True(environment.Store.TryGet(scriptUrl, out var scriptContent));
        Assert.Contains("var app = true;", scriptContent);

        var styles = html.AbpStyleBundle("TestStyles").ToHtmlString();
        var styleMatch = System.Text.RegularExpressions.Regex.Match(
            styles,
            "href=\"(?<url>[^\"]+)\""
        );
        Assert.True(styleMatch.Success, styles);
        var styleUrl = styleMatch.Groups["url"].Value;
        Assert.StartsWith("/__bundles/TestStyles.", styleUrl);
        Assert.EndsWith(".css", styleUrl);
        Assert.True(environment.Store.TryGet(styleUrl, out var styleContent));
        Assert.Contains("color: red", styleContent);

        var singleScript = html.AbpScript(
            "~/Views/Test/Index.cshtml.js",
            new { id = "index-script" }
        ).ToHtmlString();
        Assert.Contains("id=\"index-script\"", singleScript);
        Assert.Contains("defer=\"defer\"", singleScript);
        var singleMatch = System.Text.RegularExpressions.Regex.Match(
            singleScript,
            "<script[^>]*\\ssrc=\"(?<url>[^\"]+)\""
        );
        Assert.True(singleMatch.Success, singleScript);
        var singleUrl = singleMatch.Groups["url"].Value;
        Assert.StartsWith("/__bundles/script-~/Views/Test/Index.cshtml.js.", singleUrl);
        Assert.True(environment.Store.TryGet(singleUrl, out var singleContent));
        Assert.Contains("var index = true;", singleContent);

        var singleStyle = html.AbpStyle("~/Content/app.css").ToHtmlString();
        var singleStyleMatch = System.Text.RegularExpressions.Regex.Match(
            singleStyle,
            "href=\"(?<url>[^\"]+)\""
        );
        Assert.True(singleStyleMatch.Success, singleStyle);
        var singleStyleUrl = singleStyleMatch.Groups["url"].Value;
        Assert.StartsWith("/__bundles/style-~/Content/app.css.", singleStyleUrl);
        Assert.True(environment.Store.TryGet(singleStyleUrl, out _));

        var modalUrl = url.AbpScriptUrl("~/Views/Test/Modal.cshtml.js");
        Assert.StartsWith("/__bundles/script-~/Views/Test/Modal.cshtml.js.", modalUrl);
        Assert.EndsWith(".js", modalUrl);
        Assert.True(environment.Store.TryGet(modalUrl, out var modalContent));
        Assert.Contains("var modal = true;", modalContent);
    }

    [Fact]
    public void DeferScripts_List_Should_Apply_Defer_To_Matching_Scripts_Only()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.DeferScripts.Add("DeferredScripts");
                options.ScriptBundles.Add("DeferredScripts", bundle => bundle.AddFiles(
                    "~/Content/deferred.js"
                ));
                options.ScriptBundles.Add("NormalScripts", bundle => bundle.AddFiles(
                    "~/Content/normal.js"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/deferred.js"] = "var deferred = true;",
                ["Content/normal.js"] = "var normal = true;"
            }
        );

        using var scope = environment.CreateScope();
        var html = CreateHtmlHelper(CreateRequestContext(scope.ServiceProvider));

        var deferred = html.AbpScriptBundle("DeferredScripts").ToHtmlString();
        var normal = html.AbpScriptBundle("NormalScripts").ToHtmlString();

        Assert.Contains("defer=\"defer\"", deferred);
        Assert.DoesNotContain("defer", normal);
    }

    [Fact]
    public void Html_Helpers_Should_Throw_When_Request_Services_Are_Not_Available()
    {
        var requestContext = CreateRequestContext(requestServices: null);
        var html = CreateHtmlHelper(requestContext);

        Assert.Throws<Volo.Abp.AbpException>(() =>
            html.AbpScriptBundle("Missing")
        );
    }

    [Fact]
    public async Task Middleware_Should_Serve_Bundle_And_Support_Conditional_Requests()
    {
        var store = new BundleStore();
        store.Set("/__bundles/Test.js", "var x = 1;");
        store.Set("/__bundles/Test.css", "body { color: red; }");
        var middleware = new AbpBundleMiddleware(
            store,
            Microsoft.Extensions.Options.Options.Create(new AbpBundlingOptions())
        );

        var context = OwinTestHelper.CreateContext(
            method: "GET",
            path: "/__bundles/Test.js",
            configure: c => c.Response.Body = new MemoryStream()
        );
        var nextCalled = false;
        await middleware.InvokeAsync(context, () =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal("application/javascript; charset=utf-8", context.Response.ContentType);
        Assert.Equal("public,max-age=31536000", context.Response.Headers["Cache-Control"]);
        Assert.Equal("var x = 1;", ReadBody(context));
        var etag = context.Response.Headers["ETag"];
        Assert.False(string.IsNullOrEmpty(etag));

        var notModified = OwinTestHelper.CreateContext(
            method: "GET",
            path: "/__bundles/Test.js",
            configure: c =>
            {
                c.Request.Headers.Set("If-None-Match", etag);
                c.Response.Body = new MemoryStream();
            }
        );
        await middleware.InvokeAsync(notModified, () => Task.CompletedTask);

        Assert.Equal(304, notModified.Response.StatusCode);
        Assert.Equal(string.Empty, ReadBody(notModified));

        var head = OwinTestHelper.CreateContext(
            method: "HEAD",
            path: "/__bundles/Test.css",
            configure: c => c.Response.Body = new MemoryStream()
        );
        await middleware.InvokeAsync(head, () => Task.CompletedTask);

        Assert.Equal(200, head.Response.StatusCode);
        Assert.Equal("text/css; charset=utf-8", head.Response.ContentType);
        Assert.Equal(string.Empty, ReadBody(head));
        Assert.True(head.Response.ContentLength > 0);
    }

    [Theory]
    [InlineData("GET", "/Content/app.js")]
    [InlineData("GET", "/__bundles/Missing.js")]
    [InlineData("POST", "/__bundles/Test.js")]
    public async Task Middleware_Should_Pass_Through_Non_Bundle_Requests(string method, string path)
    {
        var store = new BundleStore();
        store.Set("/__bundles/Test.js", "var x = 1;");
        var middleware = new AbpBundleMiddleware(
            store,
            Microsoft.Extensions.Options.Options.Create(new AbpBundlingOptions())
        );
        var context = OwinTestHelper.CreateContext(
            method: method,
            path: path,
            configure: c => c.Response.Body = new MemoryStream()
        );
        var nextCalled = false;

        await middleware.InvokeAsync(context, () =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task UseAbpBundling_Should_Serve_Bundles_Through_Owin_Pipeline()
    {
        using var host = MvcTestOwinHost.Create(configurePipeline: app => app.UseAbpBundling());
        var store = host.Bootstrapper.ServiceProvider.GetRequiredService<IBundleStore>();
        store.Set("/__bundles/Pipeline.js", "var pipeline = true;");

        var context = OwinTestHelper.CreateContext(
            method: "GET",
            path: "/__bundles/Pipeline.js",
            configure: c => c.Response.Body = new MemoryStream()
        );

        await host.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal("application/javascript; charset=utf-8", context.Response.ContentType);
        Assert.Equal("var pipeline = true;", ReadBody(context));
    }

    [Fact]
    public async Task Middleware_Should_Use_Configured_Bundle_Folder_Name()
    {
        var store = new BundleStore();
        store.Set("/assets/bundles/Custom.js", "var custom = true;");
        var middleware = new AbpBundleMiddleware(
            store,
            Microsoft.Extensions.Options.Options.Create(new AbpBundlingOptions
            {
                BundleFolderName = "assets/bundles"
            })
        );
        var context = OwinTestHelper.CreateContext(
            method: "GET",
            path: "/assets/bundles/Custom.js",
            configure: c => c.Response.Body = new MemoryStream()
        );
        var nextCalled = false;

        await middleware.InvokeAsync(context, () =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal("var custom = true;", ReadBody(context));
    }

    private static RequestContext CreateRequestContext(IServiceProvider? requestServices)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/Views/Test"));
        request.SetupGet(r => r.Path).Returns("/Views/Test");
        request.SetupGet(r => r.RawUrl).Returns("/Views/Test");

        var response = new Mock<HttpResponseBase>();
        response
            .Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
            .Returns((string path) => path);

        var items = new Dictionary<string, object>();
        if (requestServices != null)
        {
            items[AbpAspNetConsts.OwinEnvironmentKey] = new Dictionary<string, object>
            {
                [AbpAspNetConsts.RequestServicesKey] = requestServices
            };
        }

        var httpContext = new Mock<HttpContextBase>();
        httpContext.SetupGet(c => c.Items).Returns(items);
        httpContext.SetupGet(c => c.Request).Returns(request.Object);
        httpContext.SetupGet(c => c.Response).Returns(response.Object);

        return new RequestContext(httpContext.Object, new RouteData());
    }

    private static HtmlHelper CreateHtmlHelper(RequestContext requestContext)
    {
        var viewDataContainer = new Mock<IViewDataContainer>();
        viewDataContainer
            .SetupGet(container => container.ViewData)
            .Returns(new ViewDataDictionary());
        var viewContext = new ViewContext
        {
            RequestContext = requestContext,
            ViewData = new ViewDataDictionary()
        };

        return new HtmlHelper(viewContext, viewDataContainer.Object);
    }

    private static string ReadBody(IOwinContext context)
    {
        var stream = context.Response.Body;
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true
        );
        return reader.ReadToEnd();
    }
}
