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

public enum AbpTableBorderStyle
{
    Default,
    Bordered,
    Borderless
}

public class AbpTableOptions
{
    public bool Striped { get; set; }

    public bool StripedRows
    {
        get => Striped;
        set => Striped = value;
    }

    public bool Hover { get; set; }

    public bool HoverableRows
    {
        get => Hover;
        set => Hover = value;
    }

    public bool Bordered { get; set; }

    public bool Borderless { get; set; }

    public AbpTableBorderStyle BorderStyle { get; set; } = AbpTableBorderStyle.Default;

    public bool Small { get; set; }

    public bool Responsive { get; set; }

    public bool ResponsiveSm { get; set; }

    public bool ResponsiveMd { get; set; }

    public bool ResponsiveLg { get; set; }

    public bool ResponsiveXl { get; set; }

    public bool DarkTheme { get; set; }

    public string? Caption { get; set; }

    public string? CssClass { get; set; }

    public IList<string> Headers { get; } = new List<string>();
}

public enum AbpBorderType
{
    Default,
    _0,
    Primary,
    Secondary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark,
    White,
    Primary_0,
    Secondary_0,
    Success_0,
    Danger_0,
    Warning_0,
    Info_0,
    Light_0,
    Dark_0,
    White_0,
    Top,
    Top_0,
    Top_Primary,
    Top_Secondary,
    Top_Success,
    Top_Danger,
    Top_Warning,
    Top_Info,
    Top_Light,
    Top_Dark,
    Top_White,
    Top_Primary_0,
    Top_Secondary_0,
    Top_Success_0,
    Top_Danger_0,
    Top_Warning_0,
    Top_Info_0,
    Top_Light_0,
    Top_Dark_0,
    Top_White_0,
    Right,
    Right_0,
    Right_Primary,
    Right_Secondary,
    Right_Success,
    Right_Danger,
    Right_Warning,
    Right_Info,
    Right_Light,
    Right_Dark,
    Right_White,
    Right_Primary_0,
    Right_Secondary_0,
    Right_Success_0,
    Right_Danger_0,
    Right_Warning_0,
    Right_Info_0,
    Right_Light_0,
    Right_Dark_0,
    Right_White_0,
    Left,
    Left_0,
    Left_Primary,
    Left_Secondary,
    Left_Success,
    Left_Danger,
    Left_Warning,
    Left_Info,
    Left_Light,
    Left_Dark,
    Left_White,
    Left_Primary_0,
    Left_Secondary_0,
    Left_Success_0,
    Left_Danger_0,
    Left_Warning_0,
    Left_Info_0,
    Left_Light_0,
    Left_Dark_0,
    Left_White_0,
    Bottom,
    Bottom_0,
    Bottom_Primary,
    Bottom_Secondary,
    Bottom_Success,
    Bottom_Danger,
    Bottom_Warning,
    Bottom_Info,
    Bottom_Light,
    Bottom_Dark,
    Bottom_White,
    Bottom_Primary_0,
    Bottom_Secondary_0,
    Bottom_Success_0,
    Bottom_Danger_0,
    Bottom_Warning_0,
    Bottom_Info_0,
    Bottom_Light_0,
    Bottom_Dark_0,
    Bottom_White_0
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
    ExtraLarge,
    Fullscreen,
    FullscreenSmDown,
    FullscreenMdDown,
    FullscreenLgDown,
    FullscreenXlDown,
    FullscreenXxlDown
}

[Flags]
public enum AbpModalButtons
{
    None = 0,
    Save = 1,
    Cancel = 2,
    Close = 4
}

public enum AbpModalButtonAlignment
{
    Default,
    Start,
    Center,
    Around,
    Between,
    End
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

    public string? Icon { get; set; }

    public bool Active { get; set; }
}

public class AbpPagerModel
{
    public int CurrentPage { get; set; } = 1;

    public int PageCount { get; set; } = 1;

    public Func<int, string> UrlFactory { get; set; } = page => "#";

    public int MaxPageLinks { get; set; } = 7;
}

public enum AbpCardBackgroundType
{
    Default,
    Primary,
    Secondary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark
}

public enum AbpCardTextColorType
{
    Default,
    White,
    Primary,
    Secondary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark
}

public enum AbpCardBorderColorType
{
    Default,
    Primary,
    Secondary,
    Success,
    Danger,
    Warning,
    Info,
    Light,
    Dark
}

public class AbpCardOptions
{
    public string? Title { get; set; }

    public string? HeaderHtml { get; set; }

    public string? FooterHtml { get; set; }

    public string? CssClass { get; set; }

    public bool ShowHeader { get; set; } = true;

    public AbpCardBackgroundType Background { get; set; } = AbpCardBackgroundType.Default;

    public AbpCardTextColorType TextColor { get; set; } = AbpCardTextColorType.Default;

    public AbpCardBorderColorType Border { get; set; } = AbpCardBorderColorType.Default;

    public bool AddMarginBottomClass { get; set; } = true;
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

    public AbpModalButtons Buttons { get; set; } = AbpModalButtons.None;

    public AbpModalButtonAlignment ButtonAlignment { get; set; } = AbpModalButtonAlignment.Default;

    public string SaveButtonText { get; set; } = "Save";

    public string CancelButtonText { get; set; } = "Cancel";

    public string CloseButtonText { get; set; } = "Close";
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
