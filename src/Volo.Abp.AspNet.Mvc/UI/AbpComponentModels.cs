using System;
using System.Collections.Generic;
using System.Web;

namespace Volo.Abp.AspNet.Mvc.UI;

public enum AbpAlertType
{
    Info,
    Success,
    Warning,
    Danger,
    Primary,
    Secondary
}

public enum AbpBadgeType
{
    Secondary,
    Primary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark
}

public enum AbpButtonType
{
    Default,
    Primary,
    Secondary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark,
    Link,
    OutlinePrimary,
    OutlineSecondary,
    OutlineSuccess,
    OutlineDanger,
    OutlineWarning,
    OutlineInfo,
    OutlineLight,
    OutlineDark
}

public enum AbpButtonSize
{
    Default,
    Small,
    Medium,
    Large
}

public enum AbpButtonGroupDirection
{
    Horizontal,
    Vertical
}

public class AbpButtonGroupOptions
{
    public AbpButtonGroupDirection Direction { get; set; } = AbpButtonGroupDirection.Horizontal;

    public AbpButtonSize Size { get; set; } = AbpButtonSize.Default;

    public string? CssClass { get; set; }
}

public class AbpTableOptions
{
    public bool Striped { get; set; }

    public bool Hover { get; set; }

    public bool Bordered { get; set; }

    public bool Borderless { get; set; }

    public bool Small { get; set; }

    public bool Responsive { get; set; } = true;

    public string? Caption { get; set; }

    public string? CssClass { get; set; }

    public IList<string> Headers { get; } = new List<string>();
}

public class AbpAccordionOptions
{
    public string? Id { get; set; }

    public bool Flush { get; set; }

    public string? CssClass { get; set; }
}

public class AbpNavOptions
{
    public AbpTabStyle Style { get; set; } = AbpTabStyle.Tabs;

    public bool Vertical { get; set; }

    public bool Fill { get; set; }

    public bool Justified { get; set; }

    public string? CssClass { get; set; }
}

public class AbpNavbarOptions
{
    public string? Brand { get; set; }

    public string? BrandUrl { get; set; }

    public string Id { get; set; } = "abp-navbar";

    public bool ContainerFluid { get; set; } = true;

    public string? CssClass { get; set; }

    public string? ToggleLabel { get; set; } = "Toggle navigation";
}

public class AbpColumnOptions
{
    public int? Xs { get; set; }

    public int? Sm { get; set; }

    public int? Md { get; set; }

    public int? Lg { get; set; }

    public int? Xl { get; set; }

    public int? Xxl { get; set; }

    public int? Offset { get; set; }

    public string? CssClass { get; set; }
}

public class AbpCarouselItem
{
    public string Src { get; set; } = string.Empty;

    /// <summary>
    /// Backwards-compatible alias for <see cref="Src"/>.
    /// </summary>
    public string ImageUrl
    {
        get => Src;
        set => Src = value;
    }

    public string? Alt { get; set; }

    public string? CaptionTitle { get; set; }

    public string? Caption { get; set; }

    public bool Active { get; set; }
}

public enum AbpProgressBarType
{
    Primary,
    Success,
    Info,
    Warning,
    Danger
}

public enum AbpModalSize
{
    Default,
    Small,
    Large,
    ExtraLarge
}

public enum AbpTabStyle
{
    Tabs,
    Pills
}

public class AbpBreadcrumbItem
{
    public string Text { get; set; } = string.Empty;

    public string? Url { get; set; }

    public bool Active { get; set; }
}

public class AbpPagerModel
{
    public int CurrentPage { get; set; } = 1;

    public int PageCount { get; set; } = 1;

    public Func<int, string> UrlFactory { get; set; } = page => "#";

    public int MaxPageLinks { get; set; } = 7;
}

public class AbpCardOptions
{
    public string? Title { get; set; }

    public string? HeaderHtml { get; set; }

    public string? FooterHtml { get; set; }

    public string? CssClass { get; set; }

    public bool ShowHeader { get; set; } = true;
}

public class AbpModalOptions
{
    public string Id { get; set; } = "abp-modal";

    public string? Title { get; set; }

    public AbpModalSize Size { get; set; } = AbpModalSize.Default;

    public bool Centered { get; set; }

    public bool Scrollable { get; set; }

    public bool StaticBackdrop { get; set; }

    public bool ShowHeader { get; set; } = true;

    public string? CssClass { get; set; }

    public string? FooterHtml { get; set; }
}

public class AbpTabItem
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public IHtmlString? Content { get; set; }

    public bool Active { get; set; }
}

public class AbpListItem
{
    public string Text { get; set; } = string.Empty;

    public string? Url { get; set; }

    public bool Active { get; set; }

    public bool Disabled { get; set; }

    public string? Badge { get; set; }
}

public class AbpDropdownItem
{
    public string Text { get; set; } = string.Empty;

    public string? Url { get; set; }

    public bool Divider { get; set; }

    public bool Header { get; set; }

    public bool Disabled { get; set; }

    public bool Active { get; set; }

    public string? IconClass { get; set; }
}
