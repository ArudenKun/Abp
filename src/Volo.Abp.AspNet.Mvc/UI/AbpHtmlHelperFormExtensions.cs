using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using System.Web.Mvc.Html;
using Volo.Abp.AspNet.Mvc.DynamicForms;

namespace Volo.Abp.AspNet.Mvc.UI;

/// <summary>
/// Strongly typed MVC 5 companions for modern ABP Bootstrap form tag helpers.
/// </summary>
public static class AbpHtmlHelperFormExtensions
{
    public static IHtmlString AbpInputFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            var attributes = GetValidationAttributes(expression);
            if ((Nullable.GetUnderlyingType(descriptor.ValueType) ?? descriptor.ValueType) == typeof(bool))
            {
                descriptor.Kind = AbpFormFieldKind.Checkbox;
                return;
            }

            descriptor.Kind = AbpFormFieldKind.Input;
            if (!string.IsNullOrWhiteSpace(options?.InputType))
            {
                descriptor.InputType = options!.InputType!;
            }
            else
            {
                descriptor.InputType = AbpFormFieldRenderer.GetInputType(descriptor.ValueType, attributes);
            }

            if (descriptor.InputType == "textarea")
            {
                descriptor.Kind = AbpFormFieldKind.TextArea;
                descriptor.InputType = "text";
            }
        });
    }

    public static IHtmlString AbpTextAreaFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            descriptor.Kind = AbpFormFieldKind.TextArea;
            descriptor.Rows = options?.Rows ?? GetAttribute<TextAreaAttribute>(expression)?.Rows ?? 3;
        });
    }

    public static IHtmlString AbpCheckboxFor<TModel>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, bool>> expression,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            descriptor.Kind = AbpFormFieldKind.Checkbox;
        });
    }

    public static IHtmlString AbpSelectFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        IEnumerable<SelectListItem>? items = null,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            descriptor.Kind = AbpFormFieldKind.Select;
            descriptor.Multiple = options?.Multiple == true || IsListType(descriptor.ValueType);
            descriptor.SelectItems = ResolveItems(htmlHelper, expression, items, options, descriptor.ValueType);
        });
    }

    public static IHtmlString AbpRadioGroupFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        IEnumerable<SelectListItem>? items = null,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            var radioAttribute = GetAttribute<AbpRadioButtonAttribute>(expression);
            descriptor.Kind = AbpFormFieldKind.RadioGroup;
            descriptor.RadioInline = options?.InlineRadio ?? radioAttribute?.Inline ?? false;
            descriptor.Disabled = options?.Disabled == true || radioAttribute?.Disabled == true || descriptor.Disabled;
            descriptor.SelectItems = ResolveItems(htmlHelper, expression, items, options, descriptor.ValueType);
        });
    }

    public static IHtmlString AbpAutoCompleteSelectFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpAutoCompleteSelectOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            var attribute = GetAttribute<AutoCompleteSelectAttribute>(expression);
            var selectedValue = descriptor.Value == null
                ? null
                : Convert.ToString(descriptor.Value, CultureInfo.InvariantCulture);
            descriptor.Kind = AbpFormFieldKind.AutoCompleteSelect;
            descriptor.AutoComplete = new AbpAutoCompleteFieldOptions
            {
                ApiUrl = options?.ApiUrl ?? attribute?.ApiUrl ?? string.Empty,
                ItemsPropertyName = options?.ItemsPropertyName ?? attribute?.ItemsPropertyName,
                DisplayPropertyName = options?.DisplayPropertyName ?? attribute?.DisplayPropertyName,
                ValuePropertyName = options?.ValuePropertyName ?? attribute?.ValuePropertyName,
                FilterParamName = options?.FilterParamName ?? attribute?.FilterParamName,
                SelectedItemName = options?.SelectedItemName ?? attribute?.SelectedItemName ?? selectedValue,
                SelectedItemValue = options?.SelectedItemValue ?? attribute?.SelectedItemValue ?? selectedValue,
                AllowClear = options?.AllowClear ?? attribute?.AllowClear ?? false,
                Placeholder = options?.Placeholder ?? attribute?.Placeholder,
                ParentSelector = options?.ParentSelector ?? attribute?.ParentSelector
            };
        });
    }

    public static IHtmlString AbpDatePickerFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            descriptor.Kind = AbpFormFieldKind.DatePicker;
            descriptor.InputType = string.IsNullOrWhiteSpace(options?.InputType) ? "date" : options!.InputType!;
            descriptor.IsDatePicker = true;
        });
    }

    public static IHtmlString AbpDateRangePickerFor<TModel, TValue>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions? options = null)
    {
        return RenderExpression(htmlHelper, expression, options, descriptor =>
        {
            descriptor.Kind = AbpFormFieldKind.DateRangePicker;
        });
    }

    public static IHtmlString AbpDateRangePickerFor<TModel, TStart, TEnd>(
        this HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TStart>> startExpression,
        Expression<Func<TModel, TEnd>> endExpression,
        AbpFieldOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(startExpression, nameof(startExpression));
        Check.NotNull(endExpression, nameof(endExpression));

        options ??= new AbpFieldOptions();
        var start = CreateExpressionDescriptor(htmlHelper, startExpression, options);
        var end = CreateExpressionDescriptor(htmlHelper, endExpression, options);
        ConfigureDateRangeEndpoint(start);
        ConfigureDateRangeEndpoint(end);

        var pair = CreateDateRangePairDescriptor(start, end, options);
        return RenderRaw(htmlHelper, pair);
    }

    public static IHtmlString AbpInput(
        this HtmlHelper htmlHelper,
        string name,
        object? value = null,
        AbpFieldOptions? options = null)
    {
        return RenderRaw(htmlHelper, CreateRawDescriptor(name, value, options, AbpFormFieldKind.Input, options?.InputType ?? "text"));
    }

    public static IHtmlString AbpTextArea(
        this HtmlHelper htmlHelper,
        string name,
        object? value = null,
        AbpFieldOptions? options = null)
    {
        var descriptor = CreateRawDescriptor(name, value, options, AbpFormFieldKind.TextArea, "text");
        descriptor.Rows = options?.Rows ?? 3;
        return RenderRaw(htmlHelper, descriptor);
    }

    public static IHtmlString AbpCheckbox(
        this HtmlHelper htmlHelper,
        string name,
        bool value,
        AbpFieldOptions? options = null)
    {
        return RenderRaw(htmlHelper, CreateRawDescriptor(name, value, options, AbpFormFieldKind.Checkbox, "checkbox"));
    }

    public static IHtmlString AbpSelect(
        this HtmlHelper htmlHelper,
        string name,
        object? value,
        IEnumerable<SelectListItem>? items,
        AbpFieldOptions? options = null)
    {
        var descriptor = CreateRawDescriptor(name, value, options, AbpFormFieldKind.Select, "select");
        descriptor.Multiple = options?.Multiple == true || IsListType(value?.GetType() ?? typeof(string));
        descriptor.SelectItems = items?.ToList() ?? options?.SelectItems ?? new List<SelectListItem>();
        return RenderRaw(htmlHelper, descriptor);
    }

    public static IHtmlString AbpRadioGroup(
        this HtmlHelper htmlHelper,
        string name,
        object? value,
        IEnumerable<SelectListItem>? items,
        AbpFieldOptions? options = null)
    {
        var descriptor = CreateRawDescriptor(name, value, options, AbpFormFieldKind.RadioGroup, "radio");
        descriptor.RadioInline = options?.InlineRadio ?? false;
        descriptor.SelectItems = items?.ToList() ?? options?.SelectItems ?? new List<SelectListItem>();
        return RenderRaw(htmlHelper, descriptor);
    }

    public static IHtmlString AbpDatePicker(
        this HtmlHelper htmlHelper,
        string name,
        object? value = null,
        AbpFieldOptions? options = null)
    {
        var descriptor = CreateRawDescriptor(name, value, options, AbpFormFieldKind.DatePicker, options?.InputType ?? "date");
        descriptor.IsDatePicker = true;
        return RenderRaw(htmlHelper, descriptor);
    }

    public static IHtmlString AbpDateRangePicker(
        this HtmlHelper htmlHelper,
        string name,
        object? value = null,
        AbpFieldOptions? options = null)
    {
        return RenderRaw(htmlHelper, CreateRawDescriptor(name, value, options, AbpFormFieldKind.DateRangePicker, "text"));
    }

    public static IHtmlString AbpDateRangePicker(
        this HtmlHelper htmlHelper,
        string startName,
        string endName,
        object? startValue,
        object? endValue,
        AbpFieldOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(startName, nameof(startName));
        Check.NotNullOrWhiteSpace(endName, nameof(endName));
        options ??= new AbpFieldOptions();

        var endpointOptions = new AbpFieldOptions
        {
            Required = options.Required,
            ReadOnly = options.ReadOnly,
            Disabled = options.Disabled,
            Format = options.Format,
            RequiredSymbols = options.RequiredSymbols
        };
        var start = CreateRawDescriptor(startName, startValue, endpointOptions, AbpFormFieldKind.Input, "date");
        var end = CreateRawDescriptor(endName, endValue, endpointOptions, AbpFormFieldKind.Input, "date");
        ConfigureDateRangeEndpoint(start);
        ConfigureDateRangeEndpoint(end);

        var pair = CreateDateRangePairDescriptor(start, end, options);
        return RenderRaw(htmlHelper, pair);
    }

    public static IHtmlString AbpAutoCompleteSelect(
        this HtmlHelper htmlHelper,
        string name,
        object? value,
        AbpAutoCompleteSelectOptions options)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(name, nameof(name));
        Check.NotNull(options, nameof(options));

        var descriptor = CreateRawDescriptor(name, value, options, AbpFormFieldKind.AutoCompleteSelect, "select");
        var selectedValue = value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        descriptor.AutoComplete = new AbpAutoCompleteFieldOptions
        {
            ApiUrl = options.ApiUrl ?? string.Empty,
            ItemsPropertyName = options.ItemsPropertyName,
            DisplayPropertyName = options.DisplayPropertyName,
            ValuePropertyName = options.ValuePropertyName,
            FilterParamName = options.FilterParamName,
            SelectedItemName = options.SelectedItemName ?? selectedValue,
            SelectedItemValue = options.SelectedItemValue ?? selectedValue,
            AllowClear = options.AllowClear,
            Placeholder = options.Placeholder,
            ParentSelector = options.ParentSelector
        };
        return RenderRaw(htmlHelper, descriptor);
    }

    private static IHtmlString RenderExpression<TModel, TValue>(
        HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions? options,
        Action<AbpFormFieldDescriptor> configure)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(expression, nameof(expression));

        options ??= new AbpFieldOptions();
        var descriptor = CreateExpressionDescriptor(htmlHelper, expression, options);
        if (!string.IsNullOrWhiteSpace(options.Name))
        {
            descriptor.Name = options.Name!;
        }

        if (!string.IsNullOrWhiteSpace(options.Id))
        {
            descriptor.Id = options.Id!;
        }

        configure(descriptor);
        var html = AbpFormFieldRenderer.Render(descriptor);
        if (options.SuppressLabel)
        {
            html = RemoveLabel(html);
        }

        return new HtmlString(WrapColumn(html, options.ColumnSize));
    }

    private static AbpFormFieldDescriptor CreateExpressionDescriptor<TModel, TValue>(
        HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        AbpFieldOptions options)
    {
        var metadata = ModelMetadata.FromLambdaExpression(expression, htmlHelper.ViewData);
        var property = GetPropertyInfo(expression);
        var attributes = property?.GetCustomAttributes(true) ?? Array.Empty<object>();
        var name = GetFieldName(htmlHelper, expression);
        var id = GenerateId(htmlHelper, expression, name);
        var displayName = options.Label ?? metadata.DisplayName ?? property?.Name ?? name;
        var required = options.Required ??
                       (property != null
                           ? attributes.OfType<RequiredAttribute>().Any()
                           : metadata.IsRequired);
        var readOnly = options.ReadOnly ||
                       attributes.OfType<ReadOnlyAttribute>().Any(attribute => attribute.IsReadOnly) ||
                       attributes.OfType<ReadOnlyInputAttribute>().Any();
        var disabled = options.Disabled || attributes.OfType<DisabledInputAttribute>().Any();
        var size = options.Size != AbpFormControlSize.Default
            ? options.Size
            : GetAttribute<FormControlSizeAttribute>(attributes)?.Size ?? AbpFormControlSize.Default;
        var placeholder = options.Placeholder ??
                          GetAttribute<PlaceholderAttribute>(attributes)?.Text ??
                          property?.GetCustomAttribute<DisplayAttribute>()?.Prompt;
        var infoText = options.InfoText ?? GetAttribute<InputInfoTextAttribute>(attributes)?.Text;
        var format = options.Format ??
                     property?.GetCustomAttribute<DisplayFormatAttribute>()?.DataFormatString;
        var autoFocus = options.AutoFocus || attributes.OfType<AutoFocusAttribute>().Any();

        return new AbpFormFieldDescriptor
        {
            Name = name,
            Id = id,
            Label = displayName,
            Value = metadata.Model,
            ValueType = metadata.ModelType,
            Required = required,
            ReadOnly = readOnly,
            Disabled = disabled,
            Size = size,
            RequiredSymbols = options.RequiredSymbols,
            Placeholder = placeholder,
            InfoText = infoText,
            Format = format,
            AutoFocus = autoFocus,
            CssClass = options.CssClass,
            HtmlAttributes = options.HtmlAttributes.Count > 0 ? options.HtmlAttributes : null,
            ValidationAttributes = attributes.OfType<Attribute>().ToList()
        };
    }

    private static void ConfigureDateRangeEndpoint(AbpFormFieldDescriptor descriptor)
    {
        descriptor.Kind = AbpFormFieldKind.Input;
        descriptor.InputType = "date";
    }

    private static AbpFormFieldDescriptor CreateDateRangePairDescriptor(
        AbpFormFieldDescriptor start,
        AbpFormFieldDescriptor end,
        AbpFieldOptions options)
    {
        var size = options.Size != AbpFormControlSize.Default
            ? options.Size
            : start.Size != AbpFormControlSize.Default
                ? start.Size
                : end.Size;

        return new AbpFormFieldDescriptor
        {
            Name = options.Name ?? start.Name + "__" + end.Name,
            Id = options.Id ?? AbpDynamicFormRenderer.SanitizeId(start.Id + "_" + end.Id),
            Label = options.Label ?? start.Label + " - " + end.Label,
            Value = null,
            ValueType = typeof(string),
            Kind = AbpFormFieldKind.DateRangePickerPair,
            InputType = "text",
            Required = options.Required ?? (start.Required || end.Required),
            ReadOnly = options.ReadOnly || (start.ReadOnly && end.ReadOnly),
            Disabled = options.Disabled || (start.Disabled && end.Disabled),
            Size = size,
            RequiredSymbols = options.RequiredSymbols,
            Placeholder = options.Placeholder,
            InfoText = options.InfoText,
            Format = options.Format,
            AutoFocus = options.AutoFocus || start.AutoFocus || end.AutoFocus,
            CssClass = options.CssClass,
            HtmlAttributes = options.HtmlAttributes.Count > 0 ? options.HtmlAttributes : null,
            ValidationAttributes = new List<Attribute>(),
            DateRangeStart = start,
            DateRangeEnd = end
        };
    }

    private static IHtmlString RenderRaw(HtmlHelper htmlHelper, AbpFormFieldDescriptor descriptor)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        var html = AbpFormFieldRenderer.Render(descriptor);
        return new HtmlString(html);
    }

    private static AbpFormFieldDescriptor CreateRawDescriptor(
        string name,
        object? value,
        AbpFieldOptions? options,
        AbpFormFieldKind kind,
        string inputType)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));
        options ??= new AbpFieldOptions();
        var effectiveName = options.Name ?? name;

        return new AbpFormFieldDescriptor
        {
            Name = effectiveName,
            Id = options.Id ?? AbpDynamicFormRenderer.SanitizeId(effectiveName),
            Label = options.Label ?? name,
            Value = value,
            ValueType = value?.GetType() ?? typeof(string),
            Kind = kind,
            InputType = inputType,
            Required = options.Required ?? false,
            ReadOnly = options.ReadOnly,
            Disabled = options.Disabled,
            Size = options.Size,
            RequiredSymbols = options.RequiredSymbols,
            Multiple = options.Multiple,
            RadioInline = options.InlineRadio ?? false,
            Placeholder = options.Placeholder,
            InfoText = options.InfoText,
            Format = options.Format,
            AutoFocus = options.AutoFocus,
            CssClass = options.CssClass,
            HtmlAttributes = options.HtmlAttributes.Count > 0 ? options.HtmlAttributes : null
        };
    }

    private static List<SelectListItem> ResolveItems<TModel, TValue>(
        HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        IEnumerable<SelectListItem>? items,
        AbpFieldOptions? options,
        Type valueType)
    {
        if (items != null)
        {
            return items.ToList();
        }

        if (options?.SelectItems != null)
        {
            return options.SelectItems.ToList();
        }

        var selectItemsAttribute = GetAttribute<SelectItemsAttribute>(expression);
        if (selectItemsAttribute != null && htmlHelper.ViewData.Model != null)
        {
            var sourceProperty = htmlHelper.ViewData.Model.GetType().GetProperty(
                selectItemsAttribute.Name,
                BindingFlags.Instance | BindingFlags.Public
            );
            if (sourceProperty != null && sourceProperty.GetIndexParameters().Length == 0)
            {
                var sourceValue = sourceProperty.GetValue(htmlHelper.ViewData.Model);
                if (sourceValue is IEnumerable<SelectListItem> sourceItems)
                {
                    return sourceItems.ToList();
                }
            }
        }

        var underlying = Nullable.GetUnderlyingType(valueType) ?? valueType;
        if (underlying.IsEnum)
        {
            return Enum.GetValues(underlying)
                .Cast<object>()
                .Select(enumValue => new SelectListItem
                {
                    Value = Convert.ToInt64(enumValue, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                    Text = Enum.GetName(underlying, enumValue) ?? enumValue.ToString()
                })
                .ToList();
        }

        return new List<SelectListItem>();
    }

    private static PropertyInfo? GetPropertyInfo(LambdaExpression expression)
    {
        var body = expression.Body;
        if (body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
        {
            body = unary.Operand;
        }

        if (body is MemberExpression member)
        {
            return member.Member as PropertyInfo;
        }

        return null;
    }

    private static IList<Attribute> GetValidationAttributes(LambdaExpression expression)
    {
        var property = GetPropertyInfo(expression);
        return property?.GetCustomAttributes(true).OfType<Attribute>().ToList() ??
               new List<Attribute>();
    }

    private static TAttribute? GetAttribute<TAttribute>(LambdaExpression expression)
        where TAttribute : Attribute
    {
        return GetPropertyInfo(expression)?.GetCustomAttribute<TAttribute>();
    }

    private static TAttribute? GetAttribute<TAttribute>(IEnumerable<object> attributes)
        where TAttribute : Attribute
    {
        return attributes.OfType<TAttribute>().FirstOrDefault();
    }

    private static string GetFieldName<TModel, TValue>(
        HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression)
    {
        var name = ExpressionHelper.GetExpressionText(expression);
        var prefix = htmlHelper.ViewData.TemplateInfo?.HtmlFieldPrefix;
        if (!string.IsNullOrEmpty(prefix))
        {
            return prefix + "." + name;
        }

        return name;
    }

    private static string GenerateId<TModel, TValue>(
        HtmlHelper<TModel> htmlHelper,
        Expression<Func<TModel, TValue>> expression,
        string name)
    {
        var id = htmlHelper.IdFor(expression)?.ToString();
        return string.IsNullOrWhiteSpace(id)
            ? AbpDynamicFormRenderer.SanitizeId(name)
            : id!;
    }

    private static string RemoveLabel(string html)
    {
        var start = html.IndexOf("<label", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return html;
        }

        var end = html.IndexOf("</label>", start, StringComparison.OrdinalIgnoreCase);
        if (end < 0)
        {
            return html;
        }

        end += "</label>".Length;
        if (end < html.Length && html[end] == '\r')
        {
            end++;
        }

        if (end < html.Length && html[end] == '\n')
        {
            end++;
        }

        return html.Remove(start, end - start);
    }

    private static string WrapColumn(string html, int? columnSize)
    {
        if (!columnSize.HasValue || columnSize.Value <= 0 || columnSize.Value > 12)
        {
            return html;
        }

        return "<div class=\"col-12 col-sm-" +
               columnSize.Value.ToString(CultureInfo.InvariantCulture) +
               "\">" +
               html +
               "</div>";
    }

    private static bool IsListType(Type type)
    {
        if (type == typeof(string))
        {
            return false;
        }

        return type.IsArray || typeof(System.Collections.IEnumerable).IsAssignableFrom(type);
    }
}
