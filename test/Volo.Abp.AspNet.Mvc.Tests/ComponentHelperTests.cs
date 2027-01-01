using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.UI;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ComponentHelperTests
{
    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private static (HtmlHelper Html, StringWriter Writer) CreateHtmlHelper()
    {
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var viewData = new ViewDataDictionary();
        var writer = new StringWriter();
        var viewContext = new ViewContext
        {
            HttpContext = httpContext,
            RouteData = new System.Web.Routing.RouteData(),
            ViewData = viewData,
            Writer = writer
        };

        return (new HtmlHelper(viewContext, new TestViewDataContainer(viewData)), writer);
    }

    [Fact]
    public void Leaf_Components_Should_Render_Bootstrap_Markup()
    {
        var (html, _) = CreateHtmlHelper();

        var alert = html.AbpAlert("Saved", AbpAlertType.Success, dismissible: true, heading: "Done").ToHtmlString();
        Assert.Contains("alert-success", alert);
        Assert.Contains("alert-dismissible", alert);
        Assert.Contains("alert-heading", alert);
        Assert.Contains("data-bs-dismiss=\"alert\"", alert);
        Assert.Contains("Saved", alert);

        var badge = html.AbpBadge("New", AbpBadgeType.Primary, pill: true).ToHtmlString();
        Assert.Contains("badge", badge);
        Assert.Contains("rounded-pill", badge);
        Assert.Contains("bg-primary", badge);

        var button = html.AbpButton(
            "Save",
            AbpButtonType.OutlinePrimary,
            AbpButtonSize.Small,
            iconClass: "fa fa-save"
        ).ToHtmlString();
        Assert.Contains("btn-outline-primary", button);
        Assert.Contains("btn-sm", button);
        Assert.Contains("fa fa-save", button);
        Assert.Contains("Save", button);

        var link = html.AbpLinkButton("Open", "/books", AbpButtonType.Secondary).ToHtmlString();
        Assert.Contains("<a", link);
        Assert.Contains("href=\"/books\"", link);
        Assert.Contains("btn-secondary", link);

        var progress = html.AbpProgressBar(65, AbpProgressBarType.Success, striped: true, animated: true, showLabel: true).ToHtmlString();
        Assert.Contains("bg-success", progress);
        Assert.Contains("progress-bar-striped", progress);
        Assert.Contains("progress-bar-animated", progress);
        Assert.Contains("width:65%", progress);
        Assert.Contains("65%", progress);

        var breadcrumb = html.AbpBreadcrumb(new[]
        {
            new AbpBreadcrumbItem { Text = "Home", Url = "/" },
            new AbpBreadcrumbItem { Text = "Books", Active = true }
        }).ToHtmlString();
        Assert.Contains("aria-label=\"breadcrumb\"", breadcrumb);
        Assert.Contains("href=\"/\"", breadcrumb);
        Assert.Contains("breadcrumb-item", breadcrumb);
        Assert.Contains("active", breadcrumb);

        var pagination = html.AbpPagination(new AbpPagerModel
        {
            CurrentPage = 2,
            PageCount = 5,
            UrlFactory = page => "/books?page=" + page
        }).ToHtmlString();
        Assert.Contains("aria-label=\"pagination\"", pagination);
        Assert.Contains("href=\"/books?page=1\"", pagination);
        Assert.Contains("active", pagination);
        Assert.Contains("href=\"/books?page=3\"", pagination);

        var tooltip = html.AbpTooltip("Info", "Tooltip title", "bottom").ToHtmlString();
        Assert.Contains("data-bs-toggle=\"tooltip\"", tooltip);
        Assert.Contains("data-bs-placement=\"bottom\"", tooltip);
        Assert.Contains("title=\"Tooltip title\"", tooltip);

        var popover = html.AbpPopover("Details", "Title", "Body", "right").ToHtmlString();
        Assert.Contains("data-bs-toggle=\"popover\"", popover);
        Assert.Contains("data-bs-content=\"Body\"", popover);
        Assert.Contains("data-bs-placement=\"right\"", popover);

        var figure = html.AbpFigure("/img/cover.png", "Cover", "Cover image").ToHtmlString();
        Assert.Contains("<figure", figure);
        Assert.Contains("figure-img", figure);
        Assert.Contains("img-fluid", figure);
        Assert.Contains("src=\"/img/cover.png\"", figure);
        Assert.Contains("figcaption", figure);
        Assert.Contains("Cover", figure);

        var blockquote = html.AbpBlockquote("A quote", "Someone").ToHtmlString();
        Assert.Contains("<blockquote", blockquote);
        Assert.Contains("blockquote-footer", blockquote);
        Assert.Contains("Someone", blockquote);
    }

    [Fact]
    public void Buttons_Should_Map_All_Button_Types_And_Sizes()
    {
        var (html, _) = CreateHtmlHelper();

        Assert.Contains("btn-secondary", html.AbpButton("Default", AbpButtonType.Default).ToHtmlString());
        Assert.Contains("btn-primary", html.AbpButton("Primary").ToHtmlString());
        Assert.Contains("btn-danger", html.AbpButton("Danger", AbpButtonType.Danger).ToHtmlString());
        Assert.Contains("btn-outline-danger", html.AbpButton("Outline", AbpButtonType.OutlineDanger).ToHtmlString());
        Assert.Contains("btn-link", html.AbpButton("Link", AbpButtonType.Link).ToHtmlString());
        Assert.Contains("btn-lg", html.AbpButton("Large", size: AbpButtonSize.Large).ToHtmlString());
        Assert.Contains("w-100", html.AbpButton("Block", block: true).ToHtmlString());
        Assert.Contains("disabled=\"disabled\"", html.AbpButton("Disabled", disabled: true).ToHtmlString());
    }

    [Fact]
    public void Container_Components_Should_Render_Expected_Structure()
    {
        var (html, writer) = CreateHtmlHelper();

        using (html.AbpCard(new AbpCardOptions { Title = "Card title", FooterHtml = "<span>Footer</span>" }))
        {
            writer.Write("<p>Body</p>");
        }

        var cardHtml = writer.ToString();
        Assert.Contains("card-header", cardHtml);
        Assert.Contains("Card title", cardHtml);
        Assert.Contains("card-body", cardHtml);
        Assert.Contains("<p>Body</p>", cardHtml);
        Assert.Contains("card-footer", cardHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpModal(new AbpModalOptions
        {
            Id = "test-modal",
            Title = "Edit",
            Size = AbpModalSize.Large,
            Centered = true,
            FooterHtml = "<button>Save</button>"
        }))
        {
            writer.Write("<p>Modal body</p>");
        }

        var modalHtml = writer.ToString();
        Assert.Contains("id=\"test-modal\"", modalHtml);
        Assert.Contains("modal-dialog", modalHtml);
        Assert.Contains("modal-lg", modalHtml);
        Assert.Contains("modal-dialog-centered", modalHtml);
        Assert.Contains("modal-title", modalHtml);
        Assert.Contains("Edit", modalHtml);
        Assert.Contains("Modal body", modalHtml);
        Assert.Contains("modal-footer", modalHtml);

        var tabs = html.AbpTabs("demo", new[]
        {
            new AbpTabItem { Title = "First", Content = new HtmlString("<p>One</p>") },
            new AbpTabItem { Title = "Second", Content = new HtmlString("<p>Two</p>"), Active = true }
        }, AbpTabStyle.Pills).ToHtmlString();
        Assert.Contains("nav-pills", tabs);
        Assert.Contains("data-bs-toggle=\"tab\"", tabs);
        Assert.Contains("tab-pane", tabs);
        Assert.Contains("active", tabs);
        Assert.Contains("<p>Two</p>", tabs);

        writer.GetStringBuilder().Clear();
        using (html.AbpAccordion(new AbpAccordionOptions { Id = "faq", Flush = true }))
        {
            writer.Write(html.AbpAccordionItem("faq-1", "Question", new HtmlString("<p>Answer</p>"), expanded: true));
        }

        var accordionHtml = writer.ToString();
        Assert.Contains("accordion", accordionHtml);
        Assert.Contains("accordion-flush", accordionHtml);
        Assert.Contains("id=\"faq\"", accordionHtml);
        Assert.Contains("data-bs-toggle=\"collapse\"", accordionHtml);
        Assert.Contains("aria-expanded=\"true\"", accordionHtml);
        Assert.Contains("<p>Answer</p>", accordionHtml);

        var collapse = html.AbpCollapse("c1", "Collapse", new HtmlString("<p>Hidden</p>")).ToHtmlString();
        Assert.Contains("accordion", collapse);
        Assert.Contains("data-bs-target=\"#c1\"", collapse);

        var dropdown = html.AbpDropdown("Menu", new[]
        {
            new AbpDropdownItem { Text = "Edit", Url = "/edit", IconClass = "fa fa-edit" },
            new AbpDropdownItem { Divider = true },
            new AbpDropdownItem { Text = "Disabled", Disabled = true }
        }).ToHtmlString();
        Assert.Contains("dropdown-toggle", dropdown);
        Assert.Contains("dropdown-menu", dropdown);
        Assert.Contains("dropdown-divider", dropdown);
        Assert.Contains("disabled", dropdown);

        var list = html.AbpListGroup(new[]
        {
            new AbpListItem { Text = "One", Url = "/one", Active = true, Badge = "2" },
            new AbpListItem { Text = "Two", Disabled = true }
        }, flush: true).ToHtmlString();
        Assert.Contains("list-group", list);
        Assert.Contains("list-group-flush", list);
        Assert.Contains("list-group-item-action", list);
        Assert.Contains("active", list);
        Assert.Contains("badge", list);
        Assert.Contains("disabled", list);
    }

    [Fact]
    public void Nav_Grid_Table_ButtonGroup_And_Carousel_Should_Render()
    {
        var (html, writer) = CreateHtmlHelper();

        using (html.AbpNav(new AbpNavOptions { Style = AbpTabStyle.Pills, Vertical = true, Fill = true }))
        {
            writer.Write(html.AbpNavItem("Home", "/", active: true));
            writer.Write(html.AbpNavItem("Disabled", disabled: true));
        }

        var navHtml = writer.ToString();
        Assert.Contains("nav-pills", navHtml);
        Assert.Contains("flex-column", navHtml);
        Assert.Contains("nav-fill", navHtml);
        Assert.Contains("nav-link", navHtml);
        Assert.Contains("active", navHtml);
        Assert.Contains("disabled", navHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpNavbar(new AbpNavbarOptions { Brand = "Sample", BrandUrl = "/", Id = "main-nav" }))
        {
            writer.Write("<ul class=\"navbar-nav\"></ul>");
        }

        var navbarHtml = writer.ToString();
        Assert.Contains("navbar", navbarHtml);
        Assert.Contains("navbar-expand-lg", navbarHtml);
        Assert.Contains("navbar-brand", navbarHtml);
        Assert.Contains("href=\"/\"", navbarHtml);
        Assert.Contains("data-bs-target=\"#main-nav-content\"", navbarHtml);
        Assert.Contains("navbar-collapse", navbarHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpContainer(fluid: true))
        using (html.AbpRow("g-3"))
        using (html.AbpColumn(new AbpColumnOptions { Sm = 6, Md = 4, Offset = 2 }))
        {
            writer.Write("<span>Cell</span>");
        }

        var gridHtml = writer.ToString();
        Assert.Contains("container-fluid", gridHtml);
        Assert.Contains("row", gridHtml);
        Assert.Contains("g-3", gridHtml);
        Assert.Contains("col-12", gridHtml);
        Assert.Contains("col-sm-6", gridHtml);
        Assert.Contains("col-md-4", gridHtml);
        Assert.Contains("offset-2", gridHtml);
        Assert.Contains("Cell", gridHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpTable(new AbpTableOptions
        {
            Striped = true,
            Hover = true,
            Bordered = true,
            Small = true,
            Responsive = true,
            Caption = "Books"
        }))
        {
            writer.Write("<tr><td>Dune</td></tr>");
        }

        var tableHtml = writer.ToString();
        Assert.Contains("table-responsive", tableHtml);
        Assert.Contains("table-striped", tableHtml);
        Assert.Contains("table-hover", tableHtml);
        Assert.Contains("table-bordered", tableHtml);
        Assert.Contains("table-sm", tableHtml);
        Assert.Contains("<caption>Books</caption>", tableHtml);
        Assert.Contains("<tbody>", tableHtml);
        Assert.Contains("<td>Dune</td>", tableHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpButtonGroup(new AbpButtonGroupOptions
        {
            Direction = AbpButtonGroupDirection.Vertical,
            Size = AbpButtonSize.Large
        }))
        {
            writer.Write(html.AbpButton("One", AbpButtonType.Secondary));
        }

        var groupHtml = writer.ToString();
        Assert.Contains("btn-group", groupHtml);
        Assert.Contains("btn-group-vertical", groupHtml);
        Assert.Contains("btn-group-lg", groupHtml);
        Assert.Contains("btn-secondary", groupHtml);

        writer.GetStringBuilder().Clear();
        using (html.AbpButtonToolbar("justify-content-end"))
        {
            writer.Write(html.AbpButton("One"));
        }

        Assert.Contains("btn-toolbar", writer.ToString());
        Assert.Contains("justify-content-end", writer.ToString());

        var carousel = html.AbpCarousel(
            "cover-carousel",
            new[]
            {
                new AbpCarouselItem
                {
                    Src = "/img/1.png",
                    Alt = "First image",
                    CaptionTitle = "First",
                    Caption = "First caption"
                },
                new AbpCarouselItem
                {
                    Src = "/img/2.png",
                    Alt = "Second image",
                    CaptionTitle = "Second",
                    Caption = "Second caption",
                    Active = true
                }
            },
            indicators: true,
            controls: true
        ).ToHtmlString();

        Assert.Contains("id=\"cover-carousel\"", carousel);
        Assert.Contains("carousel-indicators", carousel);
        Assert.Contains("carousel-inner", carousel);
        Assert.Contains("carousel-item", carousel);
        Assert.Contains("active", carousel);
        Assert.Contains("src=\"/img/1.png\"", carousel);
        Assert.Contains("alt=\"First image\"", carousel);
        Assert.Contains("carousel-caption", carousel);
        Assert.Contains("carousel-control-next", carousel);
    }

    [Fact]
    public void AbpCarousel_Should_Match_Abp_Carousel_TagHelper_Defaults_And_Markup()
    {
        var (html, _) = CreateHtmlHelper();
        var items = new[]
        {
            new AbpCarouselItem
            {
                Src = "/img/1.png",
                Alt = "First image",
                CaptionTitle = "Title <1>",
                Caption = "Caption <1>"
            },
            new AbpCarouselItem
            {
                Src = "/img/2.png",
                Alt = "Second image"
            }
        };

        var defaultHtml = html.AbpCarousel("default-carousel", items).ToHtmlString();
        Assert.Contains("id=\"default-carousel\"", defaultHtml);
        Assert.Contains("data-bs-ride=\"carousel\"", defaultHtml);
        Assert.Contains("carousel", defaultHtml);
        Assert.Contains("slide", defaultHtml);
        Assert.Contains("carousel-inner", defaultHtml);
        Assert.Contains("carousel-item", defaultHtml);
        Assert.Contains("src=\"/img/2.png\"", defaultHtml);
        Assert.Contains("alt=\"Second image\"", defaultHtml);
        Assert.DoesNotContain("carousel-fade", defaultHtml);
        Assert.DoesNotContain("carousel-indicators", defaultHtml);
        Assert.DoesNotContain("carousel-control-prev", defaultHtml);
        Assert.DoesNotContain("carousel-control-next", defaultHtml);
        Assert.Contains("Title &lt;1&gt;", defaultHtml);
        Assert.Contains("Caption &lt;1&gt;", defaultHtml);
        Assert.Contains("<h5>", defaultHtml);
        Assert.Contains("<p>", defaultHtml);
        Assert.True(
            defaultHtml.IndexOf("carousel-item active", StringComparison.Ordinal) >= 0 ||
            (defaultHtml.IndexOf("carousel-item", StringComparison.Ordinal) >= 0 &&
             defaultHtml.IndexOf("active", StringComparison.Ordinal) >= 0)
        );

        var generatedIdHtml = html.AbpCarousel(null, items).ToHtmlString();
        Assert.Matches("id=\"C[0-9a-f]{32}\"", generatedIdHtml);

        var fullHtml = html.AbpCarousel(
            "full-carousel",
            items,
            indicators: true,
            controls: true,
            crossfade: true
        ).ToHtmlString();

        Assert.Contains("carousel-fade", fullHtml);
        Assert.Contains("<ol", fullHtml);
        Assert.Contains("data-bs-target=\"#full-carousel\"", fullHtml);
        Assert.Contains("data-bs-slide-to=\"0\"", fullHtml);
        Assert.Contains("data-bs-slide-to=\"1\"", fullHtml);
        Assert.Contains("<li", fullHtml);
        Assert.Contains("class=\"carousel-control-prev\"", fullHtml);
        Assert.Contains("href=\"#full-carousel\"", fullHtml);
        Assert.Contains("role=\"button\"", fullHtml);
        Assert.Contains("data-bs-slide=\"prev\"", fullHtml);
        Assert.Contains("data-bs-slide=\"next\"", fullHtml);
        Assert.Contains("carousel-control-prev-icon", fullHtml);
        Assert.Contains("carousel-control-next-icon", fullHtml);
        Assert.Contains("visually-hidden", fullHtml);
        Assert.Contains(">Previous</span>", fullHtml);
        Assert.Contains(">Next</span>", fullHtml);
        Assert.Contains("carousel-caption", fullHtml);
        Assert.Contains("d-none", fullHtml);
        Assert.Contains("d-md-block", fullHtml);

        // Explicit active items are respected; when none is active the first is selected.
        var explicitActive = html.AbpCarousel(
            "active-carousel",
            new[]
            {
                new AbpCarouselItem { Src = "/1.png" },
                new AbpCarouselItem { Src = "/2.png", Active = true }
            },
            indicators: true
        ).ToHtmlString();
        Assert.Contains("data-bs-slide-to=\"1\"", explicitActive);
        Assert.Contains("active", explicitActive);
    }

    [Fact]
    public void AbpBorder_Should_Match_Abp_Border_TagHelper_Mapping()
    {
        var (html, _) = CreateHtmlHelper();

        Assert.Equal("border", html.AbpBorderClass(AbpBorderType.Default));
        Assert.Equal("border-0", html.AbpBorderClass(AbpBorderType._0));
        Assert.Equal("border border-primary", html.AbpBorderClass(AbpBorderType.Primary));
        Assert.Equal("border-0 border-primary", html.AbpBorderClass(AbpBorderType.Primary_0));
        Assert.Equal("border-top", html.AbpBorderClass(AbpBorderType.Top));
        Assert.Equal("border-top-0 border-danger", html.AbpBorderClass(AbpBorderType.Top_Danger_0));
        Assert.Equal("border-right", html.AbpBorderClass(AbpBorderType.Right));
        Assert.Equal("border-left", html.AbpBorderClass(AbpBorderType.Left));
        Assert.Equal("border-bottom border-white", html.AbpBorderClass(AbpBorderType.Bottom_White));

        var markup = html.AbpBorder(
            "Boxed",
            AbpBorderType.Top_Primary_0,
            "div",
            new Dictionary<string, string> { ["id"] = "border-box" }
        ).ToHtmlString();

        Assert.Contains("<div", markup);
        Assert.Contains("border-top-0", markup);
        Assert.Contains("border-primary", markup);
        Assert.Contains("id=\"border-box\"", markup);
        Assert.Contains(">Boxed</div>", markup);
    }

    [Fact]
    public void AlertLink_ButtonBusyText_And_Table_Options_Should_Render()
    {
        var (html, writer) = CreateHtmlHelper();

        var link = html.AbpAlertLink("details", "/details", new Dictionary<string, string>
        {
            ["target"] = "_blank"
        }).ToHtmlString();
        Assert.Contains("class=\"alert-link", link);
        Assert.Contains("href=\"/details\"", link);
        Assert.Contains("target=\"_blank\"", link);
        Assert.Contains(">details</a>", link);

        var button = html.AbpButton("Save", busyText: "Saving...").ToHtmlString();
        Assert.Contains("data-busy-text=\"Saving...\"", button);

        using (html.AbpTable(new AbpTableOptions
        {
            ResponsiveMd = true,
            DarkTheme = true,
            BorderStyle = AbpTableBorderStyle.Borderless,
            StripedRows = true,
            HoverableRows = true,
            Small = true,
            Headers = { "Name", "Price" }
        }))
        {
            writer.Write("<tr><td>Dune</td></tr>");
        }

        var table = writer.ToString();
        Assert.Contains("<div class=\"table-responsive-md\">", table);
        Assert.Contains("table-dark", table);
        Assert.Contains("table-borderless", table);
        Assert.Contains("table-striped", table);
        Assert.Contains("table-hover", table);
        Assert.Contains("table-sm", table);
        Assert.Contains("<thead><tr><th>Name</th><th>Price</th></tr></thead>", table);
    }

    [Fact]
    public void AbpCard_Color_And_Margin_Options_Should_Render()
    {
        var (html, writer) = CreateHtmlHelper();

        using (html.AbpCard(new AbpCardOptions
        {
            Title = "Colored",
            Background = AbpCardBackgroundType.Success,
            TextColor = AbpCardTextColorType.White,
            Border = AbpCardBorderColorType.Dark,
            AddMarginBottomClass = false
        }))
        {
            writer.Write("body");
        }

        var markup = writer.ToString();
        Assert.Contains("bg-success", markup);
        Assert.Contains("text-white", markup);
        Assert.Contains("border-dark", markup);
        Assert.DoesNotContain("mb-3", markup);

        writer.GetStringBuilder().Clear();
        using (html.AbpCard())
        {
            writer.Write("default");
        }

        Assert.Contains("mb-3", writer.ToString());
    }

    [Fact]
    public void AbpModal_StaticBackdrop_Fullscreen_And_Footer_Buttons_Should_Render()
    {
        var (html, writer) = CreateHtmlHelper();

        using (html.AbpModal(new AbpModalOptions
        {
            Id = "confirm-modal",
            Title = "Confirm",
            Size = AbpModalSize.FullscreenMdDown,
            StaticBackdrop = true,
            Buttons = AbpModalButtons.Save | AbpModalButtons.Close,
            ButtonAlignment = AbpModalButtonAlignment.Between
        }))
        {
            writer.Write("content");
        }

        var modal = writer.ToString();
        Assert.Contains("id=\"confirm-modal\"", modal);
        Assert.Contains("role=\"dialog\"", modal);
        Assert.Contains("role=\"document\"", modal);
        Assert.Contains("data-bs-backdrop=\"static\"", modal);
        Assert.Contains("modal-fullscreen-md-down", modal);
        Assert.Contains("modal-footer", modal);
        Assert.Contains("justify-content-between", modal);
        Assert.Contains("data-bs-dismiss=\"modal\"", modal);
        Assert.Contains("type=\"submit\"", modal);
        Assert.Contains("btn-primary", modal);
        Assert.Contains("Close", modal);
        Assert.Contains("Save", modal);
    }
}
