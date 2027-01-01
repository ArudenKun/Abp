using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Mvc.Web;
using Volo.Abp.Localization;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class WebViewPageLocalizationTests
{
    [Fact]
    public void WebViewPage_Should_Localize_With_Default_Resource_Type_And_Current_Culture()
    {
        using var host = CreateHost();
        var viewContext = CreateViewContext(host.Bootstrapper.ServiceProvider);
        var page = new TestWebViewPage { ViewContext = viewContext };
        var typedPage = new TestTypedWebViewPage { ViewContext = viewContext };

        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            Assert.Equal("Hello", page.LValue("Hello"));
            Assert.Equal("Hello World!", page.LFormat("Greeting", "World"));
            Assert.Equal("Hello", typedPage.LValue("Hello"));
            Assert.Equal("Hello World!", typedPage.LFormat("Greeting", "World"));

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
            Assert.Equal("Bonjour", page.LValue("Hello"));
            Assert.Equal("Bonjour Monde !", page.LFormat("Greeting", "Monde"));
            Assert.Equal("Bonjour", typedPage.LValue("Hello"));
            Assert.Equal("Bonjour Monde !", typedPage.LFormat("Greeting", "Monde"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void WebViewPage_Should_Localize_With_Explicit_Culture_Without_Changing_Ambient_Culture()
    {
        using var host = CreateHost();
        var viewContext = CreateViewContext(host.Bootstrapper.ServiceProvider);
        var page = new TestWebViewPage { ViewContext = viewContext };
        var typedPage = new TestTypedWebViewPage { ViewContext = viewContext };

        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

            Assert.Equal("Bonjour", page.LValue("Hello", CultureInfo.GetCultureInfo("fr")));
            Assert.Equal(
                "Bonjour Monde !",
                page.LFormat("Greeting", CultureInfo.GetCultureInfo("fr"), "Monde")
            );
            Assert.Equal("Bonjour", typedPage.LValue("Hello", CultureInfo.GetCultureInfo("fr")));
            Assert.Equal(
                "Bonjour Monde !",
                typedPage.LFormat("Greeting", CultureInfo.GetCultureInfo("fr"), "Monde")
            );
            Assert.Equal("en", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void WebViewPage_Should_Support_Resource_Source_Overrides_And_Ls()
    {
        using var host = CreateHost();
        var viewContext = CreateViewContext(host.Bootstrapper.ServiceProvider);
        var page = new TestWebViewPage { ViewContext = viewContext };

        Assert.Equal("Hello", page.LValue("Hello"));

        page.UseResource(typeof(TestViewPageOtherResource));
        Assert.Equal("Other hello", page.LValue("Hello"));
        Assert.Equal("Other hello World", page.LFormat("OtherGreeting", "World"));

        page.UseSource("TestViewPageOther");
        Assert.Equal("Other hello", page.LValue("Hello"));

        Assert.Equal("Other hello", page.LsValue("TestViewPageOther", "Hello"));
        Assert.Equal(
            "Autre bonjour",
            page.LsValue("TestViewPageOther", "Hello", CultureInfo.GetCultureInfo("fr"))
        );
        Assert.Equal(
            "Other hello World",
            page.LsFormat("TestViewPageOther", "OtherGreeting", "World")
        );
        Assert.Equal(
            "Autre bonjour Monde",
            page.LsFormat(
                "TestViewPageOther",
                "OtherGreeting",
                CultureInfo.GetCultureInfo("fr"),
                "Monde"
            )
        );

        page.UseResource(null);
        page.UseSource(null);
        Assert.Equal("Hello", page.LValue("Hello"));
    }

    private static MvcTestOwinHost CreateHost()
    {
        return MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpLocalizationOptions>(options =>
            {
                var resource = options.Resources.Add<TestViewPageResource>("en");
                resource.Contributors.Add(
                    new TestLocalizationResourceContributor(
                        new Dictionary<string, Dictionary<string, string>>
                        {
                            ["en"] = new Dictionary<string, string>
                            {
                                ["Hello"] = "Hello",
                                ["Greeting"] = "Hello {0}!"
                            },
                            ["fr"] = new Dictionary<string, string>
                            {
                                ["Hello"] = "Bonjour",
                                ["Greeting"] = "Bonjour {0} !"
                            }
                        }
                    )
                );

                var otherResource = options.Resources.Add<TestViewPageOtherResource>("en");
                otherResource.Contributors.Add(
                    new TestLocalizationResourceContributor(
                        new Dictionary<string, Dictionary<string, string>>
                        {
                            ["en"] = new Dictionary<string, string>
                            {
                                ["Hello"] = "Other hello",
                                ["OtherGreeting"] = "Other hello {0}"
                            },
                            ["fr"] = new Dictionary<string, string>
                            {
                                ["Hello"] = "Autre bonjour",
                                ["OtherGreeting"] = "Autre bonjour {0}"
                            }
                        }
                    )
                );

                options.DefaultResourceType = typeof(TestViewPageResource);
            });
        });
    }

    private static ViewContext CreateViewContext(IServiceProvider services)
    {
        var items = new Dictionary<string, object>
        {
            [AbpAspNetConsts.OwinEnvironmentKey] = new Dictionary<string, object>
            {
                [AbpAspNetConsts.RequestServicesKey] = services
            }
        };

        var httpContext = new Mock<HttpContextBase>();
        httpContext.SetupGet(c => c.Items).Returns(items);

        var routeData = new RouteData();
        routeData.Values["controller"] = "Books";
        routeData.Values["action"] = "Index";
        var requestContext = new RequestContext(httpContext.Object, routeData);
        var viewData = new ViewDataDictionary();

        return new ViewContext
        {
            RequestContext = requestContext,
            HttpContext = httpContext.Object,
            RouteData = routeData,
            ViewData = viewData,
            Writer = new StringWriter()
        };
    }

    private sealed class TestWebViewPage : AbpWebViewPage
    {
        public override void Execute()
        {
        }

        public string LValue(string name) => L(name);

        public string LFormat(string name, params object[] args) => L(name, args);

        public string LValue(string name, CultureInfo culture) => L(name, culture);

        public string LFormat(string name, CultureInfo culture, params object[] args) =>
            L(name, culture, args);

        public string LsValue(string sourceName, string name) => Ls(sourceName, name);

        public string LsFormat(string sourceName, string name, params object[] args) =>
            Ls(sourceName, name, args);

        public string LsValue(string sourceName, string name, CultureInfo culture) =>
            Ls(sourceName, name, culture);

        public string LsFormat(
            string sourceName,
            string name,
            CultureInfo culture,
            params object[] args) =>
            Ls(sourceName, name, culture, args);

        public void UseResource(Type? resourceType) => LocalizationResource = resourceType;

        public void UseSource(string? sourceName) => LocalizationSourceName = sourceName;
    }

    private sealed class TestTypedWebViewPage : AbpWebViewPage<TestModel>
    {
        public override void Execute()
        {
        }

        public string LValue(string name) => L(name);

        public string LFormat(string name, params object[] args) => L(name, args);

        public string LValue(string name, CultureInfo culture) => L(name, culture);

        public string LFormat(string name, CultureInfo culture, params object[] args) =>
            L(name, culture, args);
    }

    private sealed class TestModel
    {
    }
}

[LocalizationResourceName("TestViewPage")]
public class TestViewPageResource
{
}

[LocalizationResourceName("TestViewPageOther")]
public class TestViewPageOtherResource
{
}

internal sealed class TestLocalizationResourceContributor : ILocalizationResourceContributor
{
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _texts;

    public TestLocalizationResourceContributor(
        IReadOnlyDictionary<string, Dictionary<string, string>> texts)
    {
        _texts = texts.ToDictionary(
            x => x.Key,
            x => (IReadOnlyDictionary<string, string>)x.Value
        );
    }

    public bool IsDynamic => false;

    public void Initialize(LocalizationResourceInitializationContext context)
    {
    }

    public LocalizedString? GetOrNull(string cultureName, string name)
    {
        if (_texts.TryGetValue(cultureName, out var texts) &&
            texts.TryGetValue(name, out var value))
        {
            return new LocalizedString(name, value);
        }

        return null;
    }

    public void Fill(string cultureName, Dictionary<string, LocalizedString> dictionary)
    {
        if (!_texts.TryGetValue(cultureName, out var texts))
        {
            return;
        }

        foreach (var text in texts)
        {
            dictionary[text.Key] = new LocalizedString(text.Key, text.Value);
        }
    }

    public Task FillAsync(
        string cultureName,
        Dictionary<string, LocalizedString> dictionary)
    {
        Fill(cultureName, dictionary);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> GetSupportedCulturesAsync()
    {
        return Task.FromResult<IEnumerable<string>>(_texts.Keys.ToList());
    }
}
