using System;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.UI;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ViewRendererTests
{
    private sealed class StubController : Controller
    {
    }

    private sealed class TestView : IView
    {
        private readonly string _name;

        public TestView(string name)
        {
            _name = name;
        }

        public void Render(ViewContext viewContext, TextWriter writer)
        {
            writer.Write("partial:" + _name + ":" + viewContext.ViewData.Model);
        }
    }

    private sealed class FakeViewEngine : IViewEngine
    {
        public string? RequestedPartialName { get; private set; }

        public string? ReleasedViewName { get; private set; }

        public ViewEngineResult FindPartialView(
            ControllerContext controllerContext,
            string partialViewName,
            bool useCache)
        {
            RequestedPartialName = partialViewName;
            if (partialViewName == "Exists")
            {
                return new ViewEngineResult(new TestView(partialViewName), this);
            }

            return new ViewEngineResult(new[]
            {
                "~/Views/Fake/" + partialViewName + ".cshtml"
            });
        }

        public ViewEngineResult FindView(
            ControllerContext controllerContext,
            string viewName,
            string masterName,
            bool useCache)
        {
            return new ViewEngineResult(new[]
            {
                "~/Views/Fake/" + viewName + ".cshtml"
            });
        }

        public void ReleaseView(ControllerContext controllerContext, IView view)
        {
            ReleasedViewName = "released";
        }
    }

    private sealed class TestMvcViewRenderer : MvcViewRenderer
    {
        private readonly ViewEngineCollection _engines;

        public TestMvcViewRenderer(params IViewEngine[] engines)
        {
            _engines = new ViewEngineCollection();
            foreach (var engine in engines)
            {
                _engines.Add(engine);
            }
        }

        protected override ViewEngineCollection ViewEngines => _engines;
    }

    [Fact]
    public void RenderPartial_Should_Render_View_With_Model_And_Release_View()
    {
        var engine = new FakeViewEngine();
        var renderer = new TestMvcViewRenderer(engine);
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var controllerContext = new ControllerContext(
            new RequestContext(httpContext, new RouteData()),
            new StubController()
        );

        var result = renderer.RenderPartial(controllerContext, "Exists", "Book");

        Assert.Equal("partial:Exists:Book", result.ToHtmlString());
        Assert.Equal("Exists", engine.RequestedPartialName);
        Assert.Equal("released", engine.ReleasedViewName);
    }

    [Fact]
    public void RenderPartial_From_ViewContext_Should_Use_Current_Controller_Context()
    {
        var engine = new FakeViewEngine();
        var renderer = new TestMvcViewRenderer(engine);
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var controller = new StubController();
        var controllerContext = new ControllerContext(
            new RequestContext(httpContext, new RouteData()),
            controller
        );
        controller.ControllerContext = controllerContext;
        var viewContext = new ViewContext(
            controllerContext,
            new TestView("Page"),
            new ViewDataDictionary(),
            new TempDataDictionary(),
            new StringWriter()
        );

        var result = renderer.RenderPartial(viewContext, "Exists", "Book");

        Assert.Equal("partial:Exists:Book", result.ToHtmlString());
    }

    [Fact]
    public void RenderPartial_Should_Throw_With_Searched_Locations_When_Missing()
    {
        var engine = new FakeViewEngine();
        var renderer = new TestMvcViewRenderer(engine);
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var controllerContext = new ControllerContext(
            new RequestContext(httpContext, new RouteData()),
            new StubController()
        );

        var exception = Assert.Throws<AbpException>(() =>
            renderer.RenderPartial(controllerContext, "Missing")
        );

        Assert.Contains("Missing", exception.Message);
        Assert.Contains("~/Views/Fake/Missing.cshtml", exception.Message);
    }

    [Fact]
    public void View_Renderer_Should_Be_Registered_In_Dependency_Injection()
    {
        using var host = MvcTestOwinHost.Create();
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();

        Assert.IsType<MvcViewRenderer>(
            scope.ServiceProvider.GetRequiredService<IViewRenderer>()
        );
    }
}
