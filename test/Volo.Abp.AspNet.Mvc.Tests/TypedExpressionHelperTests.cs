using System;
using System.Collections.Generic;
using System.IO;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Mvc.Ajax;
using System.Web.Routing;
using Moq;
using Volo.Abp.AspNet.Mvc.Expressions;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests
{
    public class TypedExpressionTestChildModel
    {
        public string Name { get; set; } = string.Empty;
    }

    public class TypedExpressionTestModel
    {
        public string Name { get; set; } = string.Empty;

        public TypedExpressionTestChildModel Child { get; set; } = new();

        public List<string> Items { get; set; } = new();

        public Dictionary<string, string> Values { get; set; } = new();
    }

    public class TypedExpressionTestController : Controller
    {
        public ActionResult Index()
        {
            return Content("index");
        }

        public ActionResult Child()
        {
            return Content("child");
        }

        public ActionResult Details(Guid id, int? page = null)
        {
            return Content("details");
        }

        public ActionResult IndexWithPage(int page, string? search = null)
        {
            return Content("page");
        }

        public Task<ActionResult> AsyncIndex()
        {
            return Task.FromResult<ActionResult>(Content("async"));
        }

        [ActionName("renamed-action")]
        public ActionResult OriginalName()
        {
            return Content("renamed");
        }

        [NonAction]
        public ActionResult NotAnAction()
        {
            return Content("not-action");
        }
    }

    [RouteArea("Admin")]
    public class AreaTypedExpressionController : Controller
    {
        public ActionResult Index()
        {
            return Content("area");
        }
    }

    internal static class TypedExpressionTestHost
    {
        private static readonly object RouteLock = new();

        public static void WithDefaultRoute(Action action)
        {
            lock (RouteLock)
            {
                var routes = RouteTable.Routes;
                var route = routes.MapRoute(
                    "TypedExpressionTestRoute",
                    "{controller}/{action}/{id}",
                    new { controller = "Home", action = "Index", id = UrlParameter.Optional }
                );

                try
                {
                    action();
                }
                finally
                {
                    routes.Remove(route);
                }
            }
        }

        public static Mock<HttpContextBase> CreateHttpContext()
        {
            var request = new Mock<HttpRequestBase>();
            request.SetupGet(r => r.ApplicationPath).Returns("/");
            request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/"));
            request.SetupGet(r => r.Path).Returns("/");
            request.SetupGet(r => r.RawUrl).Returns("/");
            request.SetupGet(r => r.AppRelativeCurrentExecutionFilePath).Returns("~/");
            request.SetupGet(r => r.PathInfo).Returns(string.Empty);

            var response = new Mock<HttpResponseBase>();
            response.Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
                .Returns((string path) => path);

            var httpContext = new Mock<HttpContextBase>();
            httpContext.SetupGet(c => c.Request).Returns(request.Object);
            httpContext.SetupGet(c => c.Response).Returns(response.Object);
            httpContext.SetupGet(c => c.Items).Returns(new System.Collections.Hashtable());
            return httpContext;
        }

        public static UrlHelper CreateUrlHelper()
        {
            var requestContext = new RequestContext(CreateHttpContext().Object, new RouteData());
            return new UrlHelper(requestContext, RouteTable.Routes);
        }

        public static HtmlHelper CreateHtmlHelper(StringWriter writer)
        {
            var httpContext = CreateHttpContext();
            var viewData = new ViewDataDictionary();
            var viewContext = new ViewContext
            {
                HttpContext = httpContext.Object,
                RouteData = new RouteData(),
                ViewData = viewData,
                Writer = writer,
                UnobtrusiveJavaScriptEnabled = true
            };

            return new HtmlHelper(viewContext, new TestViewDataContainer(viewData));
        }

        public static AjaxHelper CreateAjaxHelper(StringWriter writer)
        {
            var httpContext = CreateHttpContext();
            var viewData = new ViewDataDictionary();
            var viewContext = new ViewContext
            {
                HttpContext = httpContext.Object,
                RouteData = new RouteData(),
                ViewData = viewData,
                Writer = writer,
                UnobtrusiveJavaScriptEnabled = true
            };

            return new AjaxHelper(viewContext, new TestViewDataContainer(viewData));
        }

        private sealed class TestViewDataContainer : IViewDataContainer
        {
            public TestViewDataContainer(ViewDataDictionary viewData)
            {
                ViewData = viewData;
            }

            public ViewDataDictionary ViewData { get; set; }
        }
    }

    [CollectionDefinition("TypedExpressions", DisableParallelization = true)]
    public class TypedExpressionsCollection : ICollectionFixture<object>
    {
    }

    [Collection("TypedExpressions")]
    public class TypedExpressionHelperTests
    {
        [Fact]
        public void Url_Action_Should_Resolve_Controller_Action_And_Parameters()
        {
            TypedExpressionTestHost.WithDefaultRoute(() =>
            {
                var urlHelper = TypedExpressionTestHost.CreateUrlHelper();
                var id = Guid.NewGuid();
                int page = 3;

                var url = urlHelper.Action<TypedExpressionTestController>(c => c.Details(id, page));

                Assert.Equal("/TypedExpressionTest/Details/" + id + "?page=3", url);
            });
        }

        [Fact]
        public void Url_Action_Should_Support_Closures_Async_Actions_And_ActionName_Attribute()
        {
            TypedExpressionTestHost.WithDefaultRoute(() =>
            {
                var urlHelper = TypedExpressionTestHost.CreateUrlHelper();
                string search = "hello";
                int page = 2;

                Assert.Equal(
                    "/TypedExpressionTest/IndexWithPage?page=2&search=hello",
                    urlHelper.Action<TypedExpressionTestController>(c => c.IndexWithPage(page, search))
                );
                Assert.Equal(
                    "/TypedExpressionTest/AsyncIndex",
                    urlHelper.Action<TypedExpressionTestController>(c => c.AsyncIndex())
                );
                Assert.Equal(
                    "/TypedExpressionTest/renamed-action",
                    urlHelper.Action<TypedExpressionTestController>(c => c.OriginalName())
                );
            });
        }

        [Fact]
        public void Url_Action_Should_Reject_Non_Action_Expressions()
        {
            Assert.Throws<ArgumentNullException>(() =>
                TypedExpressionTestHost.CreateUrlHelper().Action<TypedExpressionTestController>(null!));

            Assert.Throws<ArgumentException>(() =>
                TypedExpressionTestHost.CreateUrlHelper().Action<TypedExpressionTestController>(c => c.ToString()));

            Assert.Throws<ArgumentException>(() =>
                TypedExpressionTestHost.CreateUrlHelper().Action<TypedExpressionTestController>(c => c.NotAnAction()));
        }

        [Fact]
        public void Html_Helpers_Should_Generate_Typed_Links_And_Forms()
        {
            TypedExpressionTestHost.WithDefaultRoute(() =>
            {
                var writer = new StringWriter();
                var htmlHelper = TypedExpressionTestHost.CreateHtmlHelper(writer);
                var id = Guid.NewGuid();

                var link = htmlHelper.ActionLink<TypedExpressionTestController>("Details", c => c.Details(id));
                Assert.Equal(
                    "<a href=\"/TypedExpressionTest/Details/" + id + "\">Details</a>",
                    link.ToHtmlString()
                );

                var asyncLink = htmlHelper.ActionLink<TypedExpressionTestController>("Async", c => c.AsyncIndex());
                Assert.Contains("href=\"/TypedExpressionTest/AsyncIndex\"", asyncLink.ToHtmlString());

                using (htmlHelper.BeginForm<TypedExpressionTestController>(c => c.Details(id), FormMethod.Post))
                {
                }

                Assert.Contains(
                    "<form action=\"/TypedExpressionTest/Details/" + id + "\" method=\"post\">",
                    writer.ToString()
                );
            });
        }

        [Fact]
        public void Ajax_Helpers_Should_Generate_Typed_Links_And_Forms()
        {
            TypedExpressionTestHost.WithDefaultRoute(() =>
            {
                var writer = new StringWriter();
                var ajaxHelper = TypedExpressionTestHost.CreateAjaxHelper(writer);
                var id = Guid.NewGuid();

                var link = ajaxHelper.ActionLink<TypedExpressionTestController>(
                    "Details",
                    c => c.Details(id),
                    ajaxOptions: new AjaxOptions { UpdateTargetId = "target" }
                );

                Assert.Contains("data-ajax=\"true\"", link.ToHtmlString());
                Assert.Contains("href=\"/TypedExpressionTest/Details/" + id + "\"", link.ToHtmlString());

                using (ajaxHelper.BeginForm<TypedExpressionTestController>(
                    c => c.Details(id),
                    ajaxOptions: new AjaxOptions { UpdateTargetId = "target" }
                ))
                {
                }

                Assert.Contains(
                    "action=\"/TypedExpressionTest/Details/" + id + "\"",
                    writer.ToString()
                );
            });
        }

        [Fact]
        public void RedirectToAction_Should_Resolve_Route_Values_And_Permanence()
        {
            var controller = new TypedExpressionTestController();
            var id = Guid.NewGuid();

            var redirect = controller.RedirectToAction(
                c => c.Details(id, 5),
                new { extra = "value" }
            );

            Assert.False(redirect.Permanent);
            Assert.Equal("TypedExpressionTest", redirect.RouteValues["Controller"]);
            Assert.Equal("Details", redirect.RouteValues["Action"]);
            Assert.Equal(id, redirect.RouteValues["id"]);
            Assert.Equal(5, redirect.RouteValues["page"]);
            Assert.Equal("value", redirect.RouteValues["extra"]);

            var permanentRedirect = controller.RedirectToActionPermanent<AreaTypedExpressionController>(
                c => c.Index()
            );

            Assert.True(permanentRedirect.Permanent);
            Assert.Equal("AreaTypedExpression", permanentRedirect.RouteValues["Controller"]);
            Assert.Equal("Index", permanentRedirect.RouteValues["Action"]);
            Assert.Equal("Admin", permanentRedirect.RouteValues["area"]);
        }

        [Fact]
        public void RedirectToAction_Should_Resolve_Namespace_Areas()
        {
            var redirect = new TypedExpressionTestController().RedirectToAction<Areas.Billing.InvoiceController>(
                c => c.Index()
            );

            Assert.Equal("Billing", redirect.RouteValues["area"]);
            Assert.Equal("Invoice", redirect.RouteValues["Controller"]);
            Assert.Equal("Index", redirect.RouteValues["Action"]);
        }

        [Fact]
        public void ModelState_AddModelError_Should_Resolve_Property_Nested_Property_And_Indexers()
        {
            var modelState = new ModelStateDictionary();

            modelState.AddModelError<TypedExpressionTestModel>(m => m.Name, "Invalid name.");
            modelState.AddModelError<TypedExpressionTestModel>(m => m.Child.Name, "Invalid child name.");
            modelState.AddModelError<TypedExpressionTestModel>(m => m.Items[0], "Invalid item.");
            modelState.AddModelError<TypedExpressionTestModel>(m => m.Values["key"], "Invalid value.");
            modelState.AddModelError<TypedExpressionTestModel>(
                m => m.Name,
                new InvalidOperationException("boom")
            );

            Assert.True(modelState.IsValid == false);
            Assert.Contains("Invalid name.", modelState["Name"]!.Errors[0].ErrorMessage);
            Assert.Equal(2, modelState["Name"]!.Errors.Count);
            Assert.Equal("boom", modelState["Name"]!.Errors[1].Exception!.Message);
            Assert.Contains("Invalid child name.", modelState["Child.Name"]!.Errors[0].ErrorMessage);
            Assert.Contains("Invalid item.", modelState["Items[0]"]!.Errors[0].ErrorMessage);
            Assert.Contains("Invalid value.", modelState["Values[key]"]!.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ModelState_AddModelError_Should_Reject_Invalid_Expressions()
        {
            var modelState = new ModelStateDictionary();

            Assert.Throws<ArgumentNullException>(() =>
                modelState.AddModelError<TypedExpressionTestModel>(null!, "error"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                modelState.AddModelError<TypedExpressionTestModel>(m => m.Name.ToUpper(), "error"));
        }
    }
}

namespace Volo.Abp.AspNet.Mvc.Tests.Areas.Billing
{
    public class InvoiceController : System.Web.Mvc.Controller
    {
        public System.Web.Mvc.ActionResult Index()
        {
            return Content("invoice");
        }
    }
}
