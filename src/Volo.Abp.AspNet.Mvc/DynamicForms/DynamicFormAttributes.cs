using System;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

[AttributeUsage(AttributeTargets.Property)]
public class DynamicFormIgnoreAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Property)]
public class DisabledInputAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Property)]
public class ReadOnlyInputAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Property)]
public class AutoFocusAttribute : Attribute
{
}

public enum AbpFormControlSize
{
    Default = 0,
    Small = 1,
    Medium = 2,
    Large = 3
}

[AttributeUsage(AttributeTargets.Property)]
public class FormControlSizeAttribute : Attribute
{
    public AbpFormControlSize Size { get; }

    public FormControlSizeAttribute(AbpFormControlSize size)
    {
        Size = size;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class DisplayOrderAttribute : Attribute
{
    public int Order { get; }

    public DisplayOrderAttribute(int order)
    {
        Order = order;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class PlaceholderAttribute : Attribute
{
    public string Text { get; }

    public PlaceholderAttribute(string text)
    {
        Text = text;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class TextAreaAttribute : Attribute
{
    public int Rows { get; set; } = 3;
}

[AttributeUsage(AttributeTargets.Property)]
public class InputInfoTextAttribute : Attribute
{
    public string Text { get; }

    public InputInfoTextAttribute(string text)
    {
        Text = text;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class AbpRadioButtonAttribute : Attribute
{
    public bool Inline { get; set; }

    public bool Disabled { get; set; }
}

[AttributeUsage(AttributeTargets.Property)]
public class SelectItemsAttribute : Attribute
{
    public string Name { get; }

    public SelectItemsAttribute(string name)
    {
        Name = name;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class AutoCompleteSelectAttribute : Attribute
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

[AttributeUsage(AttributeTargets.Property)]
public class DatePickerAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Property)]
public class DateRangePickerAttribute : Attribute
{
    public string? PickerId { get; }

    public bool IsStart { get; }

    public DateRangePickerAttribute()
    {
    }

    public DateRangePickerAttribute(string pickerId, bool isStart = false)
    {
        PickerId = pickerId;
        IsStart = isStart;
    }
}
