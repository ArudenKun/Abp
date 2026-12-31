using System.Collections.Generic;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.DynamicForms;

namespace Volo.Abp.AspNet.Mvc.UI;

public class AbpFieldOptions
{
    public string? Label { get; set; }

    public bool SuppressLabel { get; set; }

    public bool RequiredSymbols { get; set; } = true;

    public bool? Required { get; set; }

    public string? Placeholder { get; set; }

    public string? InfoText { get; set; }

    public bool ReadOnly { get; set; }

    public bool Disabled { get; set; }

    public string? CssClass { get; set; }

    public string? InputType { get; set; }

    public string? Format { get; set; }

    public bool AutoFocus { get; set; }

    public string? Id { get; set; }

    public string? Name { get; set; }

    public AbpFormControlSize Size { get; set; }

    public int Rows { get; set; } = 3;

    public bool Multiple { get; set; }

    public bool? InlineRadio { get; set; }

    public int? ColumnSize { get; set; }

    public Dictionary<string, string> HtmlAttributes { get; } = new();

    public List<SelectListItem>? SelectItems { get; set; }
}

public class AbpAutoCompleteSelectOptions : AbpFieldOptions
{
    public string? ApiUrl { get; set; }

    public string? ItemsPropertyName { get; set; }

    public string? DisplayPropertyName { get; set; }

    public string? ValuePropertyName { get; set; }

    public string? FilterParamName { get; set; }

    public string? SelectedItemName { get; set; }

    public string? SelectedItemValue { get; set; }

    public bool AllowClear { get; set; }

    public string? ParentSelector { get; set; }
}
