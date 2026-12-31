using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

internal enum AbpFormFieldKind
{
    Input,
    TextArea,
    Checkbox,
    Select,
    RadioGroup,
    AutoCompleteSelect,
    DatePicker,
    DateRangePicker,
    DateRangePickerPair
}

internal class AbpAutoCompleteFieldOptions
{
    public string ApiUrl { get; set; } = string.Empty;

    public string? ItemsPropertyName { get; set; }

    public string? DisplayPropertyName { get; set; }

    public string? ValuePropertyName { get; set; }

    public string? FilterParamName { get; set; }

    public string? SelectedItemName { get; set; }

    public string? SelectedItemValue { get; set; }

    public bool AllowClear { get; set; }

    public string? Placeholder { get; set; }

    public string? ParentSelector { get; set; }
}

internal class AbpFormFieldDescriptor
{
    public string Name { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public object? Value { get; set; }

    public Type ValueType { get; set; } = typeof(string);

    public AbpFormFieldKind Kind { get; set; } = AbpFormFieldKind.Input;

    public string InputType { get; set; } = "text";

    public bool Required { get; set; }

    public bool ReadOnly { get; set; }

    public bool Disabled { get; set; }

    public AbpFormControlSize Size { get; set; }

    public bool RequiredSymbols { get; set; } = true;

    public bool Multiple { get; set; }

    public bool RadioInline { get; set; }

    public int Rows { get; set; } = 3;

    public string? Placeholder { get; set; }

    public string? InfoText { get; set; }

    public string? Format { get; set; }

    public bool AutoFocus { get; set; }

    public string? DateRangePickerId { get; set; }

    public bool IsDateRangeStart { get; set; }

    public AbpFormFieldDescriptor? DateRangeStart { get; set; }

    public AbpFormFieldDescriptor? DateRangeEnd { get; set; }

    public string? CssClass { get; set; }

    public IDictionary<string, string>? HtmlAttributes { get; set; }

    public IList<SelectListItem>? SelectItems { get; set; }

    public IList<Attribute> ValidationAttributes { get; set; } = new List<Attribute>();

    public AbpAutoCompleteFieldOptions? AutoComplete { get; set; }

    public bool IsDatePicker { get; set; }

    public bool IsDateRangePicker { get; set; }
}
