using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

internal static class AbpFormFieldRenderer
{
    public static string Render(AbpFormFieldDescriptor field)
    {
        Check.NotNull(field, nameof(field));

        var wrapper = new TagBuilder("div");
        wrapper.AddCssClass("mb-3 abp-dynamic-form-field");
        var builder = new StringBuilder();

        switch (field.Kind)
        {
            case AbpFormFieldKind.Checkbox:
                builder.Append(RenderCheckbox(field));
                break;
            case AbpFormFieldKind.TextArea:
                builder.Append(RenderTextArea(field));
                break;
            case AbpFormFieldKind.Select:
                builder.Append(RenderSelect(field));
                break;
            case AbpFormFieldKind.RadioGroup:
                builder.Append(RenderRadioGroup(field));
                break;
            case AbpFormFieldKind.AutoCompleteSelect:
                builder.Append(RenderAutoComplete(field));
                break;
            case AbpFormFieldKind.DatePicker:
                builder.Append(RenderDatePicker(field));
                break;
            case AbpFormFieldKind.DateRangePicker:
                builder.Append(RenderDateRange(field));
                break;
            case AbpFormFieldKind.DateRangePickerPair:
                builder.Append(RenderDateRangePair(field));
                break;
            default:
                builder.Append(RenderInput(field));
                break;
        }

        if (!string.IsNullOrWhiteSpace(field.InfoText))
        {
            var info = new TagBuilder("div");
            info.AddCssClass("form-text");
            info.MergeAttribute("id", field.Id + "InfoText");
            info.InnerHtml = Encode(field.InfoText);
            builder.AppendLine(info.ToString());
        }

        wrapper.InnerHtml = builder.ToString();
        return wrapper.ToString();
    }

    public static string RenderLabel(AbpFormFieldDescriptor field)
    {
        return RenderLabel(field, field.Id);
    }

    private static string RenderLabel(AbpFormFieldDescriptor field, string targetId)
    {
        var label = new TagBuilder("label");
        label.AddCssClass("form-label");
        label.MergeAttribute("for", targetId);
        var content = Encode(field.Label);
        if (field.Required && field.RequiredSymbols)
        {
            content += " <span>*</span>";
        }

        label.InnerHtml = content;
        return label.ToString();
    }

    public static string GetInputType(Type type, IEnumerable<Attribute> attributes)
    {
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        foreach (var dataType in attributes.OfType<DataTypeAttribute>())
        {
            switch (dataType.DataType)
            {
                case DataType.EmailAddress:
                    return "email";
                case DataType.Url:
                    return "url";
                case DataType.PhoneNumber:
                    return "tel";
                case DataType.Password:
                    return "password";
                case DataType.Date:
                    return "date";
                case DataType.DateTime:
                    return "datetime-local";
                case DataType.Time:
                    return "time";
                case DataType.MultilineText:
                    return "textarea";
            }
        }

        if (underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset))
        {
            return "date";
        }

        if (underlyingType == typeof(TimeSpan))
        {
            return "time";
        }

        if (underlyingType == typeof(byte) || underlyingType == typeof(sbyte) ||
            underlyingType == typeof(short) || underlyingType == typeof(ushort) ||
            underlyingType == typeof(int) || underlyingType == typeof(uint) ||
            underlyingType == typeof(long) || underlyingType == typeof(ulong) ||
            underlyingType == typeof(float) || underlyingType == typeof(double) ||
            underlyingType == typeof(decimal))
        {
            return "number";
        }

        return "text";
    }

    public static string FormatValue(object? value, string inputType, string? format = null)
    {
        if (value == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(format))
        {
            if (format!.Contains("{0"))
            {
                return string.Format(CultureInfo.InvariantCulture, format, value);
            }

            if (value is IFormattable customFormattable)
            {
                return customFormattable.ToString(format, CultureInfo.InvariantCulture) ?? string.Empty;
            }

            return string.Format(CultureInfo.InvariantCulture, "{0:" + format + "}", value);
        }

        if (value.GetType().IsEnum)
        {
            return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        if (value is bool boolValue)
        {
            return boolValue ? "true" : "false";
        }

        if (value is DateTime dateTime)
        {
            return inputType == "date"
                ? dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : inputType == "datetime-local"
                    ? dateTime.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture)
                    : dateTime.ToString("O", CultureInfo.InvariantCulture);
        }

        if (value is DateTimeOffset dateTimeOffset)
        {
            return inputType == "date"
                ? dateTimeOffset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : inputType == "datetime-local"
                    ? dateTimeOffset.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture)
                    : dateTimeOffset.ToString("O", CultureInfo.InvariantCulture);
        }

        if (value is TimeSpan timeSpan)
        {
            return timeSpan.ToString("c", CultureInfo.InvariantCulture);
        }

        if (value is IFormattable formattable)
        {
            return formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    public static IEnumerable<string> GetSelectedValues(object? value)
    {
        if (value == null)
        {
            yield break;
        }

        if (value is string stringValue)
        {
            yield return stringValue;
            yield break;
        }

        if (value is System.Collections.IEnumerable enumerable)
        {
            foreach (var item in enumerable)
            {
                if (item != null)
                {
                    yield return Convert.ToString(item, CultureInfo.InvariantCulture) ?? string.Empty;
                }
            }

            yield break;
        }

        if (value.GetType().IsEnum)
        {
            yield return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            yield break;
        }

        yield return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static string RenderInput(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));
        var input = new TagBuilder("input");
        input.MergeAttribute("id", field.Id);
        input.MergeAttribute("name", field.Name);
        input.MergeAttribute("type", string.IsNullOrWhiteSpace(field.InputType) ? "text" : field.InputType);
        input.AddCssClass("form-control");
        if (string.Equals(field.InputType, "number", StringComparison.OrdinalIgnoreCase))
        {
            var underlyingType = Nullable.GetUnderlyingType(field.ValueType) ?? field.ValueType;
            if (underlyingType == typeof(float) ||
                underlyingType == typeof(double) ||
                underlyingType == typeof(decimal))
            {
                input.MergeAttribute("step", "any");
            }
        }

        var value = FormatValue(field.Value, field.InputType, field.Format);
        if (value.Length > 0)
        {
            input.MergeAttribute("value", value);
        }

        if (!string.IsNullOrWhiteSpace(field.Placeholder))
        {
            input.MergeAttribute("placeholder", field.Placeholder);
        }

        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            input.AddCssClass(field.CssClass);
        }

        AddSizeClass(input, "form-control", field.Size);
        if (field.AutoFocus)
        {
            input.MergeAttribute("autofocus", "autofocus");
        }

        MergeHtmlAttributes(input, field.HtmlAttributes);
        AppendValidationAttributes(input, field, field.Required, field.ReadOnly || field.Disabled);
        if (field.Disabled)
        {
            input.MergeAttribute("disabled", "disabled");
        }
        else if (field.ReadOnly)
        {
            input.MergeAttribute("readonly", "readonly");
        }

        AppendInfoAria(input, field);
        builder.AppendLine(input.ToString(TagRenderMode.SelfClosing));
        return builder.ToString();
    }

    private static string RenderTextArea(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));
        var textarea = new TagBuilder("textarea");
        textarea.MergeAttribute("id", field.Id);
        textarea.MergeAttribute("name", field.Name);
        textarea.MergeAttribute("rows", Math.Max(1, field.Rows).ToString(CultureInfo.InvariantCulture));
        textarea.AddCssClass("form-control");
        if (!string.IsNullOrWhiteSpace(field.Placeholder))
        {
            textarea.MergeAttribute("placeholder", field.Placeholder);
        }

        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            textarea.AddCssClass(field.CssClass);
        }

        AddSizeClass(textarea, "form-control", field.Size);
        if (field.AutoFocus)
        {
            textarea.MergeAttribute("autofocus", "autofocus");
        }

        MergeHtmlAttributes(textarea, field.HtmlAttributes);
        AppendValidationAttributes(textarea, field, field.Required, field.ReadOnly || field.Disabled);
        if (field.Disabled)
        {
            textarea.MergeAttribute("disabled", "disabled");
        }
        else if (field.ReadOnly)
        {
            textarea.MergeAttribute("readonly", "readonly");
        }

        AppendInfoAria(textarea, field);
        textarea.InnerHtml = Encode(FormatValue(field.Value, "text", field.Format));
        builder.AppendLine(textarea.ToString());
        return builder.ToString();
    }

    private static string RenderCheckbox(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine("    <div class=\"form-check form-switch\">");

        var checkbox = new TagBuilder("input");
        checkbox.MergeAttribute("id", field.Id);
        checkbox.MergeAttribute("name", field.Name);
        checkbox.MergeAttribute("type", "checkbox");
        checkbox.AddCssClass("form-check-input");
        checkbox.MergeAttribute("value", "true");
        if (field.Value is bool boolValue && boolValue)
        {
            checkbox.MergeAttribute("checked", "checked");
        }

        if (field.AutoFocus)
        {
            checkbox.MergeAttribute("autofocus", "autofocus");
        }

        if (field.ReadOnly || field.Disabled)
        {
            checkbox.MergeAttribute("disabled", "disabled");
        }

        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            checkbox.AddCssClass(field.CssClass);
        }

        MergeHtmlAttributes(checkbox, field.HtmlAttributes);
        AppendValidationAttributes(checkbox, field, field.Required, field.ReadOnly || field.Disabled);
        builder.Append("        ").AppendLine(checkbox.ToString(TagRenderMode.SelfClosing));

        if (!field.ReadOnly && !field.Disabled)
        {
            var hidden = new TagBuilder("input");
            hidden.MergeAttribute("type", "hidden");
            hidden.MergeAttribute("name", field.Name);
            hidden.MergeAttribute("value", "false");
            builder.Append("        ").AppendLine(hidden.ToString(TagRenderMode.SelfClosing));
        }

        var label = new TagBuilder("label");
        label.AddCssClass("form-check-label");
        label.MergeAttribute("for", field.Id);
        var labelContent = Encode(field.Label);
        if (field.Required && field.RequiredSymbols)
        {
            labelContent += " <span>*</span>";
        }

        label.InnerHtml = labelContent;
        builder.Append("        ").AppendLine(label.ToString());
        builder.AppendLine("    </div>");
        return builder.ToString();
    }

    private static string RenderSelect(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));
        var select = new TagBuilder("select");
        select.MergeAttribute("id", field.Id);
        select.MergeAttribute("name", field.Name);
        select.AddCssClass("form-control");
        if (field.Multiple)
        {
            select.MergeAttribute("multiple", "multiple");
        }

        if (field.AutoFocus)
        {
            select.MergeAttribute("autofocus", "autofocus");
        }

        if (field.Disabled)
        {
            select.MergeAttribute("disabled", "disabled");
        }
        else if (field.ReadOnly)
        {
            select.MergeAttribute("aria-readonly", "true");
            select.MergeAttribute("data-abp-readonly", "true");
        }

        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            select.AddCssClass(field.CssClass);
        }

        AddSizeClass(select, "form-control", field.Size);
        MergeHtmlAttributes(select, field.HtmlAttributes);
        AppendValidationAttributes(
            select,
            field,
            field.Required && !field.Multiple,
            field.ReadOnly || field.Disabled
        );
        AppendInfoAria(select, field);

        var options = new StringBuilder();
        if (!field.Multiple && !field.Required)
        {
            options.AppendLine("        <option value=\"\"></option>");
        }

        var selectedValues = GetSelectedValues(field.Value).ToList();
        foreach (var item in field.SelectItems ?? Array.Empty<SelectListItem>())
        {
            var option = new TagBuilder("option");
            option.MergeAttribute("value", item.Value ?? string.Empty);
            if (selectedValues.Any(selectedValue =>
                    string.Equals(selectedValue, item.Value, StringComparison.OrdinalIgnoreCase)) ||
                item.Selected)
            {
                option.MergeAttribute("selected", "selected");
            }

            if (item.Disabled)
            {
                option.MergeAttribute("disabled", "disabled");
            }

            option.InnerHtml = Encode(item.Text ?? string.Empty);
            options.Append("        ").AppendLine(option.ToString());
        }

        select.InnerHtml = options.ToString();
        builder.AppendLine(select.ToString());
        return builder.ToString();
    }

    private static string RenderRadioGroup(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));
        var group = new StringBuilder();
        var selectedValues = GetSelectedValues(field.Value).ToList();
        var index = 0;
        foreach (var item in field.SelectItems ?? Array.Empty<SelectListItem>())
        {
            var itemId = field.Id + "_" + index.ToString(CultureInfo.InvariantCulture);
            var check = new TagBuilder("div");
            check.AddCssClass("form-check");
            if (field.RadioInline)
            {
                check.AddCssClass("form-check-inline");
            }

            var input = new TagBuilder("input");
            input.MergeAttribute("id", itemId);
            input.MergeAttribute("name", field.Name);
            input.MergeAttribute("type", "radio");
            input.AddCssClass("form-check-input");
            input.MergeAttribute("value", item.Value ?? string.Empty);
            if (selectedValues.Any(selectedValue =>
                    string.Equals(selectedValue, item.Value, StringComparison.OrdinalIgnoreCase)) ||
                item.Selected)
            {
                input.MergeAttribute("checked", "checked");
            }

            if (field.AutoFocus && index == 0)
            {
                input.MergeAttribute("autofocus", "autofocus");
            }

            if (field.Disabled || field.ReadOnly || item.Disabled)
            {
                input.MergeAttribute("disabled", "disabled");
            }

            if (index == 0)
            {
                AppendValidationAttributes(
                    input,
                    field,
                    field.Required,
                    field.ReadOnly || field.Disabled || item.Disabled
                );
            }
            else if (field.Required && !(field.ReadOnly || field.Disabled || item.Disabled))
            {
                input.MergeAttribute("required", "required");
            }

            var label = new TagBuilder("label");
            label.AddCssClass("form-check-label");
            label.MergeAttribute("for", itemId);
            label.InnerHtml = Encode(item.Text ?? string.Empty);

            group.Append("        ").AppendLine(input.ToString(TagRenderMode.SelfClosing));
            group.Append("        ").AppendLine(label.ToString());
            check.InnerHtml = group.ToString();
            builder.Append(check.ToString());
            group.Clear();
            index++;
        }

        var groupWrapper = new TagBuilder("div");
        groupWrapper.MergeAttribute("role", "radiogroup");
        groupWrapper.InnerHtml = builder.ToString();
        return groupWrapper.ToString();
    }

    private static string RenderAutoComplete(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));
        var select = new TagBuilder("select");
        select.MergeAttribute("id", field.Id);
        select.MergeAttribute("name", field.Name);
        select.AddCssClass("form-control");
        select.AddCssClass("auto-complete-select");
        var autoComplete = field.AutoComplete ?? new AbpAutoCompleteFieldOptions();
        if (!string.IsNullOrWhiteSpace(autoComplete.ApiUrl))
        {
            select.MergeAttribute("data-autocomplete-api-url", autoComplete.ApiUrl);
        }

        MergeDataAttribute(select, "data-autocomplete-items-property", autoComplete.ItemsPropertyName);
        MergeDataAttribute(select, "data-autocomplete-display-property", autoComplete.DisplayPropertyName);
        MergeDataAttribute(select, "data-autocomplete-value-property", autoComplete.ValuePropertyName);
        MergeDataAttribute(select, "data-autocomplete-filter-param-name", autoComplete.FilterParamName);
        MergeDataAttribute(select, "data-autocomplete-selected-item-name", autoComplete.SelectedItemName);
        MergeDataAttribute(select, "data-autocomplete-selected-item-value", autoComplete.SelectedItemValue);
        if (autoComplete.AllowClear)
        {
            select.MergeAttribute("data-autocomplete-allow-clear", "true");
        }

        MergeDataAttribute(select, "data-autocomplete-placeholder", autoComplete.Placeholder);
        MergeDataAttribute(select, "data-autocomplete-parent-selector", autoComplete.ParentSelector);

        if (field.AutoFocus)
        {
            select.MergeAttribute("autofocus", "autofocus");
        }

        if (field.ReadOnly || field.Disabled)
        {
            select.MergeAttribute("disabled", "disabled");
        }

        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            select.AddCssClass(field.CssClass);
        }

        AddSizeClass(select, "form-control", field.Size);
        MergeHtmlAttributes(select, field.HtmlAttributes);
        AppendValidationAttributes(select, field, field.Required, field.ReadOnly || field.Disabled);
        AppendInfoAria(select, field);

        var options = new StringBuilder();
        if (field.Value != null)
        {
            var option = new TagBuilder("option");
            var selectedValue = Convert.ToString(field.Value, CultureInfo.InvariantCulture) ?? string.Empty;
            option.MergeAttribute("value", selectedValue);
            option.MergeAttribute("selected", "selected");
            option.InnerHtml = Encode(autoComplete.SelectedItemName ?? selectedValue);
            options.Append("        ").AppendLine(option.ToString());
        }

        select.InnerHtml = options.ToString();
        builder.AppendLine(select.ToString());
        return builder.ToString();
    }

    private static string RenderDatePicker(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));

        var picker = new TagBuilder("abp-date-picker");
        if (!string.IsNullOrWhiteSpace(field.DateRangePickerId))
        {
            picker.MergeAttribute("id", field.DateRangePickerId);
        }

        var isoValue = ToIsoDateValue(field.Value);
        if (!string.IsNullOrWhiteSpace(isoValue))
        {
            picker.MergeAttribute("data-date", isoValue);
        }

        if (string.Equals(field.InputType, "datetime-local", StringComparison.OrdinalIgnoreCase))
        {
            picker.MergeAttribute("data-time-picker", "true");
            picker.MergeAttribute("data-input-date-format", "YYYY-MM-DD HH:mm");
        }

        var content = new StringBuilder();
        content.AppendLine("    <div class=\"input-group\">");
        content.AppendLine("        " + RenderDatePickerTextInput(field, null, false, false));
        content.AppendLine("        " + RenderDatePickerButton("calendar", "open", field.Disabled));
        content.AppendLine("        " + RenderDatePickerButton("times", "clear", field.Disabled, true));
        content.AppendLine("    </div>");
        content.AppendLine("    " + RenderValidationMessageSpan(field));
        content.AppendLine(
            "    " + CreateHiddenDateInput(field, field.Id, field.Name, field.Value, "data-date", field.Disabled)
        );
        picker.InnerHtml = content.ToString();
        builder.AppendLine(picker.ToString());
        return builder.ToString();
    }

    private static string RenderDateRange(AbpFormFieldDescriptor field)
    {
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field));

        var picker = new TagBuilder("abp-date-range-picker");
        if (!string.IsNullOrWhiteSpace(field.DateRangePickerId))
        {
            picker.MergeAttribute("id", field.DateRangePickerId);
        }

        if (TrySplitRangeValue(field.Value, out var startValue, out var endValue))
        {
            picker.MergeAttribute("data-start-date", startValue);
            picker.MergeAttribute("data-end-date", endValue);
        }

        var content = new StringBuilder();
        content.AppendLine("    <div class=\"input-group\">");
        content.AppendLine("        " + RenderDatePickerTextInput(field, field.Id, true, true));
        content.AppendLine("        " + RenderDatePickerButton("calendar", "open", field.Disabled));
        content.AppendLine("        " + RenderDatePickerButton("times", "clear", field.Disabled, true));
        content.AppendLine("    </div>");
        content.AppendLine("    " + RenderValidationMessageSpan(field));

        picker.InnerHtml = content.ToString();
        builder.AppendLine(picker.ToString());
        return builder.ToString();
    }

    private static string RenderDateRangePair(AbpFormFieldDescriptor field)
    {
        var start = field.DateRangeStart!;
        var end = field.DateRangeEnd!;
        var builder = new StringBuilder();
        builder.AppendLine(RenderLabel(field, start.Id));

        var picker = new TagBuilder("abp-date-range-picker");
        if (!string.IsNullOrWhiteSpace(field.DateRangePickerId))
        {
            picker.MergeAttribute("id", field.DateRangePickerId);
        }

        var startIso = ToIsoDateValue(start.Value);
        if (!string.IsNullOrWhiteSpace(startIso))
        {
            picker.MergeAttribute("data-start-date", startIso);
        }

        var endIso = ToIsoDateValue(end.Value);
        if (!string.IsNullOrWhiteSpace(endIso))
        {
            picker.MergeAttribute("data-end-date", endIso);
        }

        var content = new StringBuilder();
        content.AppendLine("    <div class=\"input-group\">");
        content.AppendLine("        " + RenderDatePickerTextInput(field, null, false, false));
        content.AppendLine("        " + RenderDatePickerButton("calendar", "open", field.Disabled));
        content.AppendLine("        " + RenderDatePickerButton("times", "clear", field.Disabled, true));
        content.AppendLine("    </div>");
        content.AppendLine("    " + RenderValidationMessageSpan(start));
        content.AppendLine(
            "    " + CreateHiddenDateInput(start, start.Id, start.Name, start.Value, "data-start-date", start.Disabled)
        );
        content.AppendLine(
            "    " + CreateHiddenDateInput(end, end.Id, end.Name, end.Value, "data-end-date", end.Disabled)
        );

        picker.InnerHtml = content.ToString();
        builder.AppendLine(picker.ToString());
        return builder.ToString();
    }

    private static string RenderDatePickerTextInput(
        AbpFormFieldDescriptor field,
        string? id,
        bool includeName,
        bool includeValidation)
    {
        var input = new TagBuilder("input");
        input.MergeAttribute("type", "text");
        input.MergeAttribute("autocomplete", "off");
        input.AddCssClass("form-control");
        if (!string.IsNullOrWhiteSpace(id))
        {
            input.MergeAttribute("id", id);
        }

        if (includeName)
        {
            input.MergeAttribute("name", field.Name);
        }

        AddSizeClass(input, "form-control", field.Size);
        if (!string.IsNullOrWhiteSpace(field.CssClass))
        {
            input.AddCssClass(field.CssClass);
        }

        if (!string.IsNullOrWhiteSpace(field.Placeholder))
        {
            input.MergeAttribute("placeholder", field.Placeholder);
        }

        if (field.AutoFocus)
        {
            input.MergeAttribute("autofocus", "autofocus");
        }

        if (field.Disabled)
        {
            input.MergeAttribute("disabled", "disabled");
        }
        else if (field.ReadOnly)
        {
            input.MergeAttribute("readonly", "readonly");
        }

        if (field.Required && !(field.ReadOnly || field.Disabled))
        {
            input.MergeAttribute("required", "required");
        }

        if (!string.IsNullOrWhiteSpace(field.InfoText))
        {
            input.MergeAttribute("aria-describedby", field.Id + "InfoText");
        }

        MergeHtmlAttributes(input, field.HtmlAttributes);
        if (includeValidation)
        {
            AppendValidationAttributes(input, field, field.Required, field.ReadOnly || field.Disabled);
        }

        return input.ToString(TagRenderMode.SelfClosing);
    }

    private static string RenderDatePickerButton(string icon, string type, bool disabled, bool hide = false)
    {
        var button = new TagBuilder("button");
        button.MergeAttribute("type", "button");
        button.MergeAttribute("tabindex", "-1");
        button.MergeAttribute("data-type", type);
        button.AddCssClass("btn");
        button.AddCssClass("btn-outline-secondary");
        if (hide)
        {
            button.AddCssClass("d-none");
        }

        if (disabled)
        {
            button.MergeAttribute("disabled", "disabled");
        }

        button.InnerHtml = "<i class=\"fa fa-" + icon + "\"></i>";
        return button.ToString();
    }

    private static string RenderValidationMessageSpan(AbpFormFieldDescriptor field)
    {
        var span = new TagBuilder("span");
        span.AddCssClass("text-danger");
        span.AddCssClass("field-validation-valid");
        span.MergeAttribute("data-valmsg-for", field.Name);
        span.MergeAttribute("data-valmsg-replace", "true");
        return span.ToString();
    }

    private static string CreateHiddenDateInput(
        AbpFormFieldDescriptor field,
        string id,
        string name,
        object? value,
        string flagAttribute,
        bool disabled)
    {
        var hidden = new TagBuilder("input");
        hidden.MergeAttribute("type", "hidden");
        hidden.MergeAttribute("data-hidden-datepicker", "true");
        hidden.MergeAttribute(flagAttribute, "true");
        hidden.MergeAttribute("id", id);
        hidden.MergeAttribute("name", name);
        var formatted = FormatHiddenDateValue(value);
        if (!string.IsNullOrEmpty(formatted))
        {
            hidden.MergeAttribute("value", formatted);
        }

        if (disabled)
        {
            hidden.MergeAttribute("disabled", "disabled");
        }

        AppendValidationAttributes(hidden, field, field.Required, field.ReadOnly || field.Disabled);
        return hidden.ToString(TagRenderMode.SelfClosing);
    }

    private static string? ToIsoDateValue(object? value)
    {
        if (value == null)
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return dateTime == default ? null : dateTime.ToString("O", CultureInfo.InvariantCulture);
        }

        if (value is DateTimeOffset dateTimeOffset)
        {
            return dateTimeOffset == default ? null : dateTimeOffset.ToString("O", CultureInfo.InvariantCulture);
        }

        var text = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            return parsed.ToString("O", CultureInfo.InvariantCulture);
        }

        return text;
    }

    private static string FormatHiddenDateValue(object? value)
    {
        if (value == null)
        {
            return string.Empty;
        }

        if (value is DateTime dateTime)
        {
            return dateTime == default ? string.Empty : dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (value is DateTimeOffset dateTimeOffset)
        {
            return dateTimeOffset == default
                ? string.Empty
                : dateTimeOffset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static bool TrySplitRangeValue(object? value, out string start, out string end)
    {
        start = string.Empty;
        end = string.Empty;
        var text = value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split(new[] { " - " }, StringSplitOptions.None);
        if (parts.Length != 2)
        {
            return false;
        }

        start = parts[0].Trim();
        end = parts[1].Trim();
        return start.Length > 0 && end.Length > 0;
    }

    private static void AppendValidationAttributes(
        TagBuilder tag,
        AbpFormFieldDescriptor field,
        bool isRequired,
        bool disabledOrReadOnly)
    {
        if (isRequired && !disabledOrReadOnly)
        {
            tag.MergeAttribute("required", "required");
        }

        var displayName = string.IsNullOrWhiteSpace(field.Label) ? field.Name : field.Label;
        var hasDataVal = false;

        foreach (var attribute in field.ValidationAttributes)
        {
            switch (attribute)
            {
                case RequiredAttribute requiredAttribute:
                    hasDataVal = true;
                    tag.MergeAttribute("data-val-required", requiredAttribute.FormatErrorMessage(displayName), false);
                    break;
                case StringLengthAttribute stringLength:
                    if (stringLength.MaximumLength > 0)
                    {
                        tag.MergeAttribute("maxlength", stringLength.MaximumLength.ToString(CultureInfo.InvariantCulture), false);
                        tag.MergeAttribute("data-val-length-max", stringLength.MaximumLength.ToString(CultureInfo.InvariantCulture), false);
                    }

                    if (stringLength.MinimumLength > 0)
                    {
                        tag.MergeAttribute("minlength", stringLength.MinimumLength.ToString(CultureInfo.InvariantCulture), false);
                        tag.MergeAttribute("data-val-length-min", stringLength.MinimumLength.ToString(CultureInfo.InvariantCulture), false);
                    }

                    tag.MergeAttribute("data-val-length", stringLength.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case MinLengthAttribute minLength:
                    tag.MergeAttribute("minlength", minLength.Length.ToString(CultureInfo.InvariantCulture), false);
                    tag.MergeAttribute("data-val-length-min", minLength.Length.ToString(CultureInfo.InvariantCulture), false);
                    tag.MergeAttribute("data-val-length", minLength.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case MaxLengthAttribute maxLength:
                    tag.MergeAttribute("maxlength", maxLength.Length.ToString(CultureInfo.InvariantCulture), false);
                    tag.MergeAttribute("data-val-length-max", maxLength.Length.ToString(CultureInfo.InvariantCulture), false);
                    tag.MergeAttribute("data-val-length", maxLength.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case RangeAttribute range:
                    var minimum = FormatValidationValue(range.Minimum);
                    var maximum = FormatValidationValue(range.Maximum);
                    tag.MergeAttribute("min", minimum, false);
                    tag.MergeAttribute("max", maximum, false);
                    tag.MergeAttribute("data-val-range-min", minimum, false);
                    tag.MergeAttribute("data-val-range-max", maximum, false);
                    tag.MergeAttribute("data-val-range", range.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case RegularExpressionAttribute regex:
                    tag.MergeAttribute("pattern", regex.Pattern, false);
                    tag.MergeAttribute("data-val-regex-pattern", regex.Pattern, false);
                    tag.MergeAttribute("data-val-regex", regex.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case EmailAddressAttribute email:
                    tag.MergeAttribute("data-val-email", email.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
                case System.ComponentModel.DataAnnotations.CompareAttribute compare:
                    tag.MergeAttribute("data-val-equalto-other", "*." + compare.OtherProperty, false);
                    tag.MergeAttribute("data-val-equalto", compare.FormatErrorMessage(displayName), false);
                    hasDataVal = true;
                    break;
            }
        }

        if (field.Required)
        {
            if (!hasDataVal)
            {
                tag.MergeAttribute(
                    "data-val-required",
                    "The " + displayName + " field is required.",
                    false
                );
            }

            hasDataVal = true;
        }

        if (hasDataVal)
        {
            tag.MergeAttribute("data-val", "true", false);
        }
    }

    private static string FormatValidationValue(object? value)
    {
        if (value is DateTime dateTime)
        {
            return dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (value is DateTimeOffset dateTimeOffset)
        {
            return dateTimeOffset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static void AddSizeClass(TagBuilder tag, string prefix, AbpFormControlSize size)
    {
        if (size == AbpFormControlSize.Small)
        {
            tag.AddCssClass(prefix + "-sm");
        }
        else if (size == AbpFormControlSize.Medium)
        {
            tag.AddCssClass(prefix + "-md");
        }
        else if (size == AbpFormControlSize.Large)
        {
            tag.AddCssClass(prefix + "-lg");
        }
    }

    private static void AppendInfoAria(TagBuilder tag, AbpFormFieldDescriptor field)
    {
        if (!string.IsNullOrWhiteSpace(field.InfoText))
        {
            tag.MergeAttribute("aria-describedby", field.Id + "InfoText");
        }
    }

    private static void MergeHtmlAttributes(TagBuilder tag, IDictionary<string, string>? attributes)
    {
        if (attributes == null)
        {
            return;
        }

        foreach (var attribute in attributes)
        {
            tag.MergeAttribute(attribute.Key, attribute.Value, true);
        }
    }

    private static void MergeDataAttribute(TagBuilder tag, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            tag.MergeAttribute(name, value);
        }
    }

    private static string Encode(string? value)
    {
        return HttpUtility.HtmlEncode(value ?? string.Empty);
    }
}
