using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Moq;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Extensions;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class HelperExtensionsTests
{
    [Fact]
    public void AssetUrl_Should_Append_Version_Query_String_For_Unmapped_File()
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/"));
        var response = new Mock<HttpResponseBase>();
        response.Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
            .Returns((string path) => path);
        var httpContext = new Mock<HttpContextBase>();
        httpContext.SetupGet(c => c.Request).Returns(request.Object);
        httpContext.SetupGet(c => c.Response).Returns(response.Object);
        var requestContext = new RequestContext(httpContext.Object, new RouteData());
        var urlHelper = new UrlHelper(requestContext, new RouteCollection());

        var result = urlHelper.AssetUrl("~/Views/Books/Index.cshtml.js");

        Assert.Equal("/Views/Books/Index.cshtml.js?v=0", result);
    }

    [Fact]
    public void IsGranted_Should_Return_False_When_Request_Is_Unauthenticated()
    {
        var previousContext = HttpContext.Current;
        try
        {
            var request = new HttpRequest("", "http://localhost/", "");
            var response = new HttpResponse(new System.IO.StringWriter());
            HttpContext.Current = new HttpContext(request, response);
            var htmlHelper = CreateHtmlHelper();

            Assert.False(htmlHelper.IsGranted("Test.Permission"));
        }
        finally
        {
            HttpContext.Current = previousContext;
        }
    }

    [Fact]
    public void IsGranted_Should_Return_False_When_HttpContext_Is_Unavailable()
    {
        var previousContext = HttpContext.Current;
        try
        {
            HttpContext.Current = null;
            var htmlHelper = CreateHtmlHelper();

            Assert.False(htmlHelper.IsGranted("Test.Permission"));
        }
        finally
        {
            HttpContext.Current = previousContext;
        }
    }

    private static HtmlHelper CreateHtmlHelper()
    {
        var viewDataContainer = new Mock<IViewDataContainer>();
        viewDataContainer.SetupGet(container => container.ViewData).Returns(new ViewDataDictionary());
        return new HtmlHelper(new ViewContext(), viewDataContainer.Object);
    }
}
