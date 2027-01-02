using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Builder;
using Owin;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class BundlingInfrastructureTests
{
    [Fact]
    public void BundleFile_Should_Compare_Equality_And_Detect_External_Files()
    {
        var http = new BundleFile("http://cdn.example.com/a.js");
        var https = new BundleFile("https://cdn.example.com/a.js");
        var local = new BundleFile("~/a.js");
        var forcedExternal = new BundleFile("~/forced.js", true);
        BundleFile implicitFile = "~/implicit.js";

        Assert.True(http.IsExternalFile);
        Assert.True(https.IsExternalFile);
        Assert.False(local.IsExternalFile);
        Assert.True(forcedExternal.IsExternalFile);
        Assert.False(implicitFile.IsExternalFile);

        Assert.Equal(new BundleFile("~/a.js"), local);
        Assert.Equal(new BundleFile("~/a.js").GetHashCode(), local.GetHashCode());
        Assert.NotEqual(new BundleFile("~/b.js"), local);
        Assert.True(local.CompareTo(new BundleFile("~/b.js")) < 0);
        Assert.True(local.CompareTo(null) > 0);
        Assert.Equal(0, local.CompareTo(new BundleFile("~/a.js")));
    }

    [Fact]
    public void BundleParameterDictionary_InteractiveAuto_Should_RoundTrip_And_Ignore_Invalid_Values()
    {
        var parameters = new BundleParameterDictionary();
        Assert.False(parameters.InteractiveAuto);

        parameters.InteractiveAuto = true;
        Assert.True(parameters.InteractiveAuto);
        Assert.Equal("True", parameters[BundleParameterDictionary.InteractiveAutoPropertyName]);

        parameters.InteractiveAuto = false;
        Assert.False(parameters.InteractiveAuto);

        parameters[BundleParameterDictionary.InteractiveAutoPropertyName] = "invalid";
        Assert.False(parameters.InteractiveAuto);

        parameters[BundleParameterDictionary.InteractiveAutoPropertyName] = "true";
        Assert.True(parameters.InteractiveAuto);
    }

    [Fact]
    public void BundleStore_And_BundleCache_Should_Be_CaseInsensitive_And_Removable()
    {
        var store = new BundleStore();
        store.Set("__bundles\\Test.js", "content");
        Assert.True(store.TryGet("/__bundles/test.js", out var content));
        Assert.Equal("content", content);
        Assert.True(store.Remove("/__bundles/TEST.JS"));
        Assert.False(store.TryGet("/__bundles/Test.js", out _));
        Assert.False(store.Remove("/__bundles/Test.js"));
        Assert.Equal("/", BundleStore.NormalizePath(null!));
        Assert.Equal("/a/b", BundleStore.NormalizePath("a\\b"));

        var cache = new BundleCache();
        var calls = 0;
        var first = cache.GetOrAdd(
            "__bundles/Test.js",
            () =>
            {
                calls++;
                return new BundleCacheItem(new List<BundleFile> { "~/a.js" });
            }
        );
        var second = cache.GetOrAdd(
            "__BUNDLES/test.JS",
            () =>
            {
                calls++;
                return new BundleCacheItem(new List<BundleFile> { "~/b.js" });
            }
        );

        Assert.Same(first, second);
        Assert.Equal(1, calls);
        Assert.True(cache.Remove("__bundles/TEST.js"));
        Assert.False(cache.Remove("__bundles/Test.js"));
    }

    [Fact]
    public void ContributorCollection_Should_Remove_With_Dependencies_And_Validate_Types()
    {
        var contributors = new BundleContributorCollection();
        contributors.Add(new BundlingConfigurationTests.DependentContributor());
        Assert.Equal(2, contributors.GetAll().Count);

        contributors.Remove<BundlingConfigurationTests.DependentContributor>(
            includeDependencies: true
        );
        Assert.Empty(contributors.GetAll());

        contributors.Add(typeof(BundlingConfigurationTests.DependencyContributor));
        Assert.IsType<BundlingConfigurationTests.DependencyContributor>(
            Assert.Single(contributors.GetAll())
        );

        var notContributor = Assert.Throws<Volo.Abp.AbpException>(() =>
            contributors.Add(typeof(string))
        );
        Assert.Contains("should implement", notContributor.Message);

        var notInstantiable = Assert.Throws<Volo.Abp.AbpException>(() =>
            contributors.Add(typeof(NoPublicConstructorContributor))
        );
        Assert.Contains("Can not instantiate", notInstantiable.Message);
    }

    [Fact]
    public void BundleConfigurationExtensions_Should_Remove_Files_And_Add_External_Files()
    {
        var bundle = new BundleConfiguration("Main");
        bundle
            .AddFiles("~/a.js", "~/b.js")
            .AddExternalFiles("https://cdn.example.com/lib.js", "~/forced.js");

        bundle.RemoveFiles("~/a.js");
        bundle.RemoveFiles(fileName => fileName.EndsWith("forced.js", StringComparison.Ordinal));

        var files = bundle.Contributors
            .GetAll()
            .OfType<BundleFileContributor>()
            .SelectMany(contributor => contributor.Files)
            .ToList();

        Assert.Equal(2, files.Count);
        Assert.Equal("~/b.js", files[0].FileName);
        Assert.Equal("https://cdn.example.com/lib.js", files[1].FileName);
        Assert.True(files[1].IsExternalFile);
    }

    [Fact]
    public async Task Bundle_Should_Prefer_Prod_PreMinified_File()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.BundleAndMinify;
                options.ScriptBundles.Add("Prod", bundle => bundle.AddFiles("~/site.js"));
            },
            files: new Dictionary<string, string>
            {
                ["site.js"] = "var originalWithLongName = 1; // comment",
                ["site.prod.js"] = "var a=1;"
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Prod");

        Assert.True(environment.Store.TryGet(Assert.Single(files).FileName, out var content));
        Assert.Contains("var a=1;", content);
        Assert.DoesNotContain("originalWithLongName", content);
    }

    [Fact]
    public async Task Bundle_Should_Throw_When_Local_File_Is_Missing_In_Bundle_Mode()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add("Missing", bundle => bundle.AddFiles("~/missing.js"));
            }
        );

        var exception = await Assert.ThrowsAsync<Volo.Abp.AbpException>(() =>
            environment.CreateManager().GetScriptBundleFilesAsync("Missing")
        );
        Assert.Contains("Could not find file", exception.Message);
        Assert.Contains("missing.js", exception.Message);
    }

    [Fact]
    public async Task Empty_And_ExternalOnly_Bundles_Should_Not_Create_Bundle_Files()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add("Empty", _ => { });
                options.ScriptBundles.Add(
                    "External",
                    bundle =>
                        bundle.AddFiles(
                            "https://cdn.example.com/a.js",
                            "https://cdn.example.com/b.js"
                        )
                );
            }
        );

        var manager = environment.CreateManager();
        Assert.Empty(await manager.GetScriptBundleFilesAsync("Empty"));
        var external = await manager.GetScriptBundleFilesAsync("External");
        Assert.Equal(2, external.Count);
        Assert.All(external, file => Assert.True(file.IsExternalFile));
    }

    [Fact]
    public void WebRequestResources_Should_Fallback_To_SystemWeb_Request_And_Handle_Empty_Input()
    {
        var previousContext = HttpContext.Current;
        try
        {
            HttpContext.Current = new HttpContext(
                new HttpRequest("", "http://localhost/fallback", ""),
                new HttpResponse(new StringWriter())
            );
            var resources = new WebRequestResources(new Volo.Abp.AspNet.Owin.OwinContextAccessor());

            Assert.Empty(resources.TryAdd(null!));
            Assert.Empty(resources.TryAdd(new List<BundleFile>()));

            var first = resources.TryAdd(new List<BundleFile> { "~/a.css", "~/b.css" });
            Assert.Equal(2, first.Count);
            var second = resources.TryAdd(new List<BundleFile> { "~/b.css", "~/c.css" });
            Assert.Equal("~/c.css", Assert.Single(second).FileName);
        }
        finally
        {
            HttpContext.Current = previousContext;
        }
    }

    [Fact]
    public async Task AbpBundleHttpHandler_Should_Serve_Bundles_With_Etag_Head_And_NotFound()
    {
        using var host = MvcTestOwinHost.Create();
        var store = host.Bootstrapper.ServiceProvider.GetRequiredService<IBundleStore>();
        store.Set("/__bundles/Test.js", "var x = 1;");
        store.Set("/__bundles/Test.css", "body { color: red; }");
        var handler = new AbpBundleHttpHandler();
        Assert.False(handler.IsReusable);

        var request = new RecordingWorkerRequest("GET", "/__bundles/Test.js");
        var context = new HttpContext(request);
        handler.ProcessRequest(context);
        context.Response.Flush();

        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal(200, request.StatusCode);
        Assert.Equal("application/javascript; charset=utf-8", request.ResponseHeaders["Content-Type"]);
        Assert.Equal("10", request.ResponseHeaders["Content-Length"]);
        Assert.Equal("var x = 1;", Encoding.UTF8.GetString(request.ResponseBody.ToArray()));
        Assert.True(
            request.ResponseHeaders.TryGetValue("ETag", out var etag),
            "Response headers: " +
                string.Join(", ", request.ResponseHeaders.Select(pair => pair.Key + "=" + pair.Value))
        );
        Assert.False(string.IsNullOrWhiteSpace(etag));
        Assert.StartsWith("\"", etag);
        Assert.EndsWith("\"", etag);
        Assert.DoesNotContain("\"\"", etag);

        var notModifiedRequest = new RecordingWorkerRequest(
            "GET",
            "/__bundles/Test.js",
            requestHeaders: new Dictionary<string, string> { ["If-None-Match"] = etag }
        );
        var notModifiedContext = new HttpContext(notModifiedRequest);
        handler.ProcessRequest(notModifiedContext);
        notModifiedContext.Response.Flush();
        Assert.Equal(304, notModifiedContext.Response.StatusCode);
        Assert.Empty(notModifiedRequest.ResponseBody.ToArray());

        var headRequest = new RecordingWorkerRequest("HEAD", "/__bundles/Test.css");
        var headContext = new HttpContext(headRequest);
        handler.ProcessRequest(headContext);
        headContext.Response.Flush();
        Assert.Equal(200, headRequest.StatusCode);
        Assert.Equal("text/css; charset=utf-8", headRequest.ResponseHeaders["Content-Type"]);
        Assert.Equal("20", headRequest.ResponseHeaders["Content-Length"]);
        Assert.Empty(headRequest.ResponseBody.ToArray());

        var missingRequest = new RecordingWorkerRequest("GET", "/__bundles/Missing.js");
        var missingContext = new HttpContext(missingRequest);
        handler.ProcessRequest(missingContext);
        missingContext.Response.Flush();
        Assert.Equal(404, missingRequest.StatusCode);
    }

    [Fact]
    public void AbpBundleHttpHandler_Should_Return_404_When_Application_Is_Not_Initialized()
    {
        using (var host = MvcTestOwinHost.Create())
        {
        }

        var handler = new AbpBundleHttpHandler();
        var request = new RecordingWorkerRequest("GET", "/__bundles/Test.js");
        var context = new HttpContext(request);
        handler.ProcessRequest(context);
        context.Response.Flush();

        Assert.Equal(404, request.StatusCode);
    }

    [Fact]
    public async Task UseAbpBundling_Should_Resolve_Middleware_After_Bootstrapper_Is_Initialized_And_Pass_Through_Without_It()
    {
        if (Volo.Abp.AspNet.Owin.AbpOwinBootstrapper.Current != null)
        {
            Volo.Abp.AspNet.Owin.AbpOwinBootstrapper.Current.Dispose();
        }

        var app = new AppBuilder();
        app.UseAbpBundling();
        app.Run(context =>
        {
            context.Response.StatusCode = 418;
            return Task.CompletedTask;
        });
        var pipeline = OwinTestHelper.BuildPipeline(app);

        var uninitializedContext = OwinTestHelper.CreateContext(
            path: "/__bundles/Late.js",
            configure: context => context.Response.Body = new MemoryStream()
        );
        await pipeline(uninitializedContext.Environment);
        Assert.Equal(418, uninitializedContext.Response.StatusCode);

        using (var host = MvcTestOwinHost.Create())
        {
            var store = host.Bootstrapper.ServiceProvider.GetRequiredService<IBundleStore>();
            store.Set("/__bundles/Late.js", "var late = true;");

            var body = new MemoryStream();
            var initializedContext = OwinTestHelper.CreateContext(
                path: "/__bundles/Late.js",
                configure: context => context.Response.Body = body
            );
            await pipeline(initializedContext.Environment);

            Assert.Equal(200, initializedContext.Response.StatusCode);
            body.Position = 0;
            using var reader = new StreamReader(body, Encoding.UTF8);
            Assert.Equal("var late = true;", reader.ReadToEnd());
        }
    }

    private sealed class RecordingWorkerRequest : HttpWorkerRequest
    {
        private readonly string _method;
        private readonly string _path;
        private readonly Dictionary<string, string> _requestHeaders;

        public int StatusCode { get; private set; }

        public Dictionary<string, string> ResponseHeaders { get; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public MemoryStream ResponseBody { get; } = new MemoryStream();

        public RecordingWorkerRequest(
            string method,
            string path,
            IDictionary<string, string>? requestHeaders = null
        )
        {
            _method = method;
            _path = path;
            _requestHeaders = new Dictionary<string, string>(
                requestHeaders ?? new Dictionary<string, string>(),
                StringComparer.OrdinalIgnoreCase
            );
        }

        public override string GetUriPath() => _path;

        public override string GetQueryString() => string.Empty;

        public override string GetRawUrl() => _path;

        public override string GetHttpVerbName() => _method;

        public override string GetHttpVersion() => "HTTP/1.1";

        public override string GetRemoteAddress() => "127.0.0.1";

        public override int GetRemotePort() => 12345;

        public override string GetLocalAddress() => "127.0.0.1";

        public override int GetLocalPort() => 80;

        public override string GetAppPath() => "/";

        public override string GetAppPathTranslated() => AppDomain.CurrentDomain.BaseDirectory;

        public override string GetFilePath() => _path;

        public override string GetPathInfo() => string.Empty;

        public override string? GetKnownRequestHeader(int index)
        {
            var name = GetKnownRequestHeaderName(index);
            return name != null && _requestHeaders.TryGetValue(name, out var value)
                ? value
                : null;
        }

        public override string? GetUnknownRequestHeader(string name)
        {
            return _requestHeaders.TryGetValue(name, out var value) ? value : null;
        }

        public override void SendStatus(int statusCode, string statusDescription)
        {
            StatusCode = statusCode;
        }

        public override void SendKnownResponseHeader(int index, string value)
        {
            ResponseHeaders[GetKnownResponseHeaderName(index)] = value;
        }

        public override void SendUnknownResponseHeader(string name, string value)
        {
            ResponseHeaders[name] = value;
        }

        public override void SendResponseFromMemory(byte[] data, int length)
        {
            ResponseBody.Write(data, 0, length);
        }

        public override void SendResponseFromFile(
            string filename,
            long offset,
            long length
        )
        {
        }

        public override void SendResponseFromFile(
            IntPtr handle,
            long offset,
            long length
        )
        {
        }

        public override void FlushResponse(bool finalFlush)
        {
        }

        public override void EndOfRequest()
        {
        }
    }

    private sealed class NoPublicConstructorContributor : BundleContributor
    {
        private NoPublicConstructorContributor()
        {
        }
    }
}
