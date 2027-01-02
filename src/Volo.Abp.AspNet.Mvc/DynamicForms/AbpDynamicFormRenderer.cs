using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Volo.Abp.AspNet.Mvc.ObjectExtending;
using Volo.Abp.Data;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

/// <summary>
/// MVC 5 equivalent of modern ABP's <c>abp-dynamic-form</c>. Renders bootstrap form fields
/// from a model's metadata and annotations.
/// </summary>
public static class AbpDynamicFormRenderer
{
    private static readonly HashSet<Type> PrimitiveFieldTypes = new()
    {
        typeof(string),
        typeof(bool),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
        typeof(decimal)
    };

    public static IHtmlString RenderForm(
        HtmlHelper htmlHelper,
        object? model,
        AbpDynamicFormOptions options)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(options, nameof(options));

        var form = new TagBuilder("form");
        form.MergeAttribute("method", string.IsNullOrWhiteSpace(options.Method) ? "post" : options.Method);

        if (!string.IsNullOrWhiteSpace(options.Action) || !string.IsNullOrWhiteSpace(options.Controller))
        {
            var routeValues = new RouteValueDictionary();
            foreach (var item in options.RouteValues)
            {
                routeValues[item.Key] = item.Value;
            }

            if (!string.IsNullOrWhiteSpace(options.Area))
            {
                routeValues["area"] = options.Area;
            }

            var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext, htmlHelper.RouteCollection);
            var url = urlHelper.Action(options.Action, options.Controller, routeValues);
            if (!string.IsNullOrWhiteSpace(url))
            {
                form.MergeAttribute("action", url);
            }
        }

        foreach (var attribute in options.HtmlAttributes)
        {
            form.MergeAttribute(attribute.Key, attribute.Value, true);
        }

        var content = new StringBuilder();
        if (System.Web.HttpContext.Current != null)
        {
            content.AppendLine(htmlHelper.AntiForgeryToken().ToHtmlString());
        }

        if (!string.IsNullOrWhiteSpace(options.BeforeFieldsHtml))
        {
            content.AppendLine(options.BeforeFieldsHtml);
        }

        content.AppendLine(RenderFields(htmlHelper, model, options).ToHtmlString());
        if (!string.IsNullOrWhiteSpace(options.AfterFieldsHtml))
        {
            content.AppendLine(options.AfterFieldsHtml);
        }

        if (options.SubmitButton)
        {
            content.Append("<div class=\"d-flex justify-content-end mt-3\">");
            content.Append("<button type=\"submit\" class=\"btn btn-primary\">");
            content.Append(HttpUtility.HtmlEncode(options.SubmitButtonText));
            content.AppendLine("</button></div>");
        }

        form.InnerHtml = content.ToString();
        return new HtmlString(form.ToString());
    }

    public static IHtmlString RenderFields(
        HtmlHelper htmlHelper,
        object? model,
        AbpDynamicFormOptions options)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(options, nameof(options));

        var fields = new List<string>();

        if (options.IncludeModelProperties && model != null)
        {
            CollectModelFields(
                htmlHelper,
                model,
                model.GetType(),
                options.HtmlFieldPrefix ?? string.Empty,
                options,
                model,
                fields
            );
        }

        if (options.IncludeExtraProperties &&
            model is IHasExtraProperties &&
            !string.IsNullOrWhiteSpace(options.ModuleName) &&
            !string.IsNullOrWhiteSpace(options.EntityName))
        {
            var extensionHtml = AbpExtensionPropertiesHtmlHelper.AbpExtensionProperties(
                htmlHelper,
                options.ModuleName!,
                options.EntityName!,
                model,
                options.IsEditForm
            ).ToHtmlString();

            if (!string.IsNullOrWhiteSpace(extensionHtml))
            {
                fields.Add(extensionHtml);
            }
        }

        var builder = new StringBuilder();
        if (options.ColumnSize.HasValue && options.ColumnSize.Value > 0 && options.ColumnSize.Value <= 12)
        {
            builder.AppendLine("<div class=\"row\">");
            foreach (var field in fields)
            {
                builder.Append("<div class=\"col-12 col-sm-")
                    .Append(options.ColumnSize.Value.ToString(CultureInfo.InvariantCulture))
                    .AppendLine("\">");
                builder.Append(field);
                builder.AppendLine("</div>");
            }

            builder.AppendLine("</div>");
        }
        else
        {
            foreach (var field in fields)
            {
                builder.Append(field);
            }
        }

        return new HtmlString(builder.ToString());
    }

    private static void CollectModelFields(
        HtmlHelper htmlHelper,
        object currentModel,
        Type currentType,
        string prefix,
        AbpDynamicFormOptions options,
        object rootModel,
        List<string> fields)
    {
        var properties = currentType
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .Select(property => new
            {
                Property = property,
                Order = property.GetCustomAttribute<DisplayOrderAttribute>()?.Order ?? 10000,
                Token = property.MetadataToken
            })
            .OrderBy(item => item.Order)
            .ThenBy(item => item.Token)
            .Select(item => item.Property)
            .ToList();
        var consumedProperties = new HashSet<string>(StringComparer.Ordinal);

        foreach (var property in properties)
        {
            if (consumedProperties.Contains(property.Name))
            {
                continue;
            }

            if (property.GetCustomAttribute<DynamicFormIgnoreAttribute>() != null)
            {
                continue;
            }

            var scaffoldColumn = property.GetCustomAttribute<ScaffoldColumnAttribute>();
            if (scaffoldColumn != null && !scaffoldColumn.Scaffold)
            {
                continue;
            }

            if (property.Name == nameof(IHasExtraProperties.ExtraProperties))
            {
                continue;
            }

            var fullName = string.IsNullOrEmpty(prefix)
                ? property.Name
                : prefix + "." + property.Name;

            if (options.ExcludedProperties.Contains(property.Name) ||
                options.ExcludedProperties.Contains(fullName))
            {
                continue;
            }

            var propertyType = property.PropertyType;
            if (IsSelectItemsList(propertyType))
            {
                continue;
            }

            var value = property.GetValue(currentModel);
            var dateRangeAttribute = property.GetCustomAttribute<DateRangePickerAttribute>();
            if (dateRangeAttribute != null)
            {
                if (dateRangeAttribute.IsStart)
                {
                    var partner = properties.FirstOrDefault(candidate =>
                        candidate != property &&
                        !consumedProperties.Contains(candidate.Name) &&
                        !options.ExcludedProperties.Contains(candidate.Name) &&
                        candidate.GetCustomAttribute<DateRangePickerAttribute>() is { } partnerAttribute &&
                        string.Equals(partnerAttribute.PickerId, dateRangeAttribute.PickerId, StringComparison.Ordinal) &&
                        !partnerAttribute.IsStart);
                    if (partner != null)
                    {
                        var partnerName = string.IsNullOrEmpty(prefix)
                            ? partner.Name
                            : prefix + "." + partner.Name;
                        var startDescriptor = CreateDescriptor(
                            htmlHelper,
                            property,
                            value,
                            fullName,
                            options,
                            rootModel
                        );
                        var endDescriptor = CreateDescriptor(
                            htmlHelper,
                            partner,
                            partner.GetValue(currentModel),
                            partnerName,
                            options,
                            rootModel
                        );
                        if (startDescriptor != null && endDescriptor != null)
                        {
                            startDescriptor.Kind = AbpFormFieldKind.Input;
                            startDescriptor.InputType = "date";
                            startDescriptor.IsDatePicker = true;
                            endDescriptor.Kind = AbpFormFieldKind.Input;
                            endDescriptor.InputType = "date";
                            endDescriptor.IsDatePicker = true;
                            var pair = CreateDateRangePairDescriptor(
                                startDescriptor,
                                endDescriptor,
                                dateRangeAttribute.PickerId,
                                startDescriptor.Label
                            );
                            fields.Add(AbpFormFieldRenderer.Render(pair));
                            consumedProperties.Add(property.Name);
                            consumedProperties.Add(partner.Name);
                            continue;
                        }
                    }
                }
                else
                {
                    var startPartner = properties.FirstOrDefault(candidate =>
                        candidate != property &&
                        !consumedProperties.Contains(candidate.Name) &&
                        candidate.GetCustomAttribute<DateRangePickerAttribute>() is { } partnerAttribute &&
                        string.Equals(partnerAttribute.PickerId, dateRangeAttribute.PickerId, StringComparison.Ordinal) &&
                        partnerAttribute.IsStart);
                    if (startPartner != null)
                    {
                        continue;
                    }
                }
            }

            if (IsNestedModelType(propertyType))
            {
                if (value == null)
                {
                    value = Activator.CreateInstance(propertyType);
                }

                if (value != null)
                {
                    CollectModelFields(
                        htmlHelper,
                        value,
                        propertyType,
                        fullName,
                        options,
                        rootModel,
                        fields
                    );
                }

                continue;
            }

            if (!IsRenderableType(propertyType))
            {
                continue;
            }

            var descriptor = CreateDescriptor(
                htmlHelper,
                property,
                value,
                fullName,
                options,
                rootModel
            );

            if (descriptor != null)
            {
                fields.Add(AbpFormFieldRenderer.Render(descriptor));
            }
        }
    }

    private static AbpFormFieldDescriptor? CreateDescriptor(
        HtmlHelper htmlHelper,
        PropertyInfo property,
        object? value,
        string name,
        AbpDynamicFormOptions options,
        object rootModel)
    {
        var attributes = property.GetCustomAttributes(true);
        var displayAttribute = attributes.OfType<DisplayAttribute>().FirstOrDefault();
        var displayFormatAttribute = attributes.OfType<DisplayFormatAttribute>().FirstOrDefault();
        var propertyType = property.PropertyType;
        var underlyingType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        var isRequired = attributes.OfType<RequiredAttribute>().Any();
        var isReadOnly = options.ReadOnly ||
                         attributes.OfType<ReadOnlyAttribute>().Any(a => a.IsReadOnly) ||
                         attributes.OfType<ReadOnlyInputAttribute>().Any();
        var placeholder = attributes.OfType<PlaceholderAttribute>().FirstOrDefault()?.Text ?? displayAttribute?.Prompt;
        var infoText = attributes.OfType<InputInfoTextAttribute>().FirstOrDefault()?.Text;

        var descriptor = new AbpFormFieldDescriptor
        {
            Name = name,
            Id = SanitizeId(name),
            Label = displayAttribute?.GetName() ?? property.Name,
            Value = value,
            ValueType = propertyType,
            Required = isRequired,
            ReadOnly = isReadOnly,
            Disabled = attributes.OfType<DisabledInputAttribute>().Any(),
            Size = attributes.OfType<FormControlSizeAttribute>().FirstOrDefault()?.Size ?? AbpFormControlSize.Default,
            RequiredSymbols = options.RequiredSymbols,
            Placeholder = placeholder,
            InfoText = infoText,
            Format = displayFormatAttribute?.DataFormatString,
            AutoFocus = attributes.OfType<AutoFocusAttribute>().Any(),
            ValidationAttributes = attributes.OfType<Attribute>().ToList()
        };

        if (underlyingType == typeof(bool))
        {
            descriptor.Kind = AbpFormFieldKind.Checkbox;
            return descriptor;
        }

        var autoComplete = attributes.OfType<AutoCompleteSelectAttribute>().FirstOrDefault();
        if (autoComplete != null)
        {
            var selectedValue = value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
            descriptor.Kind = AbpFormFieldKind.AutoCompleteSelect;
            descriptor.AutoComplete = new AbpAutoCompleteFieldOptions
            {
                ApiUrl = autoComplete.ApiUrl,
                ItemsPropertyName = autoComplete.ItemsPropertyName,
                DisplayPropertyName = autoComplete.DisplayPropertyName,
                ValuePropertyName = autoComplete.ValuePropertyName,
                FilterParamName = autoComplete.FilterParamName,
                SelectedItemName = autoComplete.SelectedItemName ?? selectedValue,
                SelectedItemValue = autoComplete.SelectedItemValue ?? selectedValue,
                AllowClear = autoComplete.AllowClear,
                Placeholder = autoComplete.Placeholder,
                ParentSelector = autoComplete.ParentSelector
            };
            return descriptor;
        }

        var dateRangePicker = attributes.OfType<DateRangePickerAttribute>().FirstOrDefault();
        if (dateRangePicker != null)
        {
            descriptor.Kind = AbpFormFieldKind.DateRangePicker;
            descriptor.DateRangePickerId = dateRangePicker.PickerId;
            descriptor.IsDateRangeStart = dateRangePicker.IsStart;
            return descriptor;
        }

        if (options.Items.TryGetValue(property.Name, out var optionItems))
        {
            descriptor.Kind = AbpFormFieldKind.Select;
            descriptor.Multiple = IsListType(propertyType);
            descriptor.SelectItems = optionItems.ToList();
            return descriptor;
        }

        var radioAttribute = attributes.OfType<AbpRadioButtonAttribute>().FirstOrDefault();
        var selectItemsAttribute = attributes.OfType<SelectItemsAttribute>().FirstOrDefault();
        if (radioAttribute != null && (underlyingType.IsEnum || selectItemsAttribute != null))
        {
            descriptor.Kind = AbpFormFieldKind.RadioGroup;
            descriptor.RadioInline = radioAttribute.Inline;
            descriptor.Disabled = radioAttribute.Disabled;
            descriptor.SelectItems = ResolveSelectItems(
                htmlHelper,
                rootModel,
                underlyingType,
                selectItemsAttribute,
                options
            );
            return descriptor;
        }

        if (underlyingType.IsEnum || selectItemsAttribute != null)
        {
            descriptor.Kind = AbpFormFieldKind.Select;
            descriptor.Multiple = IsListType(propertyType);
            descriptor.SelectItems = ResolveSelectItems(
                htmlHelper,
                rootModel,
                underlyingType,
                selectItemsAttribute,
                options
            );
            return descriptor;
        }

        if (IsNumberType(underlyingType))
        {
            descriptor.Kind = AbpFormFieldKind.Input;
            descriptor.InputType = "number";
            return descriptor;
        }

        var isTextArea = attributes.OfType<TextAreaAttribute>().Any() ||
                         attributes.OfType<DataTypeAttribute>().Any(a => a.DataType == DataType.MultilineText);
        if (isTextArea)
        {
            descriptor.Kind = AbpFormFieldKind.TextArea;
            descriptor.Rows = attributes.OfType<TextAreaAttribute>().FirstOrDefault()?.Rows ?? 3;
            return descriptor;
        }

        var inputType = AbpFormFieldRenderer.GetInputType(propertyType, attributes.OfType<Attribute>());
        if (inputType == "textarea")
        {
            descriptor.Kind = AbpFormFieldKind.TextArea;
            descriptor.Rows = 3;
            return descriptor;
        }

        descriptor.Kind = AbpFormFieldKind.Input;
        descriptor.InputType = inputType;
        if (attributes.OfType<DatePickerAttribute>().Any() ||
            underlyingType == typeof(DateTime) ||
            underlyingType == typeof(DateTimeOffset))
        {
            descriptor.Kind = AbpFormFieldKind.DatePicker;
            descriptor.IsDatePicker = true;
            if (underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset))
            {
                var dataType = attributes.OfType<DataTypeAttribute>().FirstOrDefault()?.DataType;
                descriptor.InputType = dataType == DataType.DateTime ? "datetime-local" : "date";
            }
        }

        return descriptor;
    }

    private static AbpFormFieldDescriptor CreateDateRangePairDescriptor(
        AbpFormFieldDescriptor start,
        AbpFormFieldDescriptor end,
        string? pickerId,
        string? label)
    {
        return new AbpFormFieldDescriptor
        {
            Name = start.Name + "__" + end.Name,
            Id = SanitizeId(start.Id + "_" + end.Id),
            Label = label ?? start.Label,
            Value = null,
            ValueType = typeof(string),
            Kind = AbpFormFieldKind.DateRangePickerPair,
            InputType = "text",
            Required = start.Required || end.Required,
            ReadOnly = start.ReadOnly && end.ReadOnly,
            Disabled = start.Disabled && end.Disabled,
            Size = start.Size != AbpFormControlSize.Default ? start.Size : end.Size,
            RequiredSymbols = start.RequiredSymbols,
            DateRangePickerId = pickerId,
            DateRangeStart = start,
            DateRangeEnd = end
        };
    }

    private static List<SelectListItem> ResolveSelectItems(
        HtmlHelper htmlHelper,
        object rootModel,
        Type propertyType,
        SelectItemsAttribute? selectItemsAttribute,
        AbpDynamicFormOptions options)
    {
        var underlyingType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        if (selectItemsAttribute == null)
        {
            if (!underlyingType.IsEnum)
            {
                return new List<SelectListItem>();
            }

            return Enum.GetValues(underlyingType)
                .Cast<object>()
                .Select(value => new SelectListItem
                {
                    Value = Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                    Text = GetEnumDisplayName(underlyingType, value)
                })
                .ToList();
        }

        if (options.Items.TryGetValue(selectItemsAttribute.Name, out var configuredItems))
        {
            return configuredItems.ToList();
        }

        if (htmlHelper.ViewData != null && htmlHelper.ViewData.ContainsKey(selectItemsAttribute.Name))
        {
            var viewDataValue = htmlHelper.ViewData[selectItemsAttribute.Name];
            if (viewDataValue is IEnumerable<SelectListItem> viewDataItems)
            {
                return viewDataItems.ToList();
            }
        }

        if (rootModel != null)
        {
            var sourceProperty = rootModel.GetType().GetProperty(
                selectItemsAttribute.Name,
                BindingFlags.Instance | BindingFlags.Public
            );

            if (sourceProperty != null && sourceProperty.GetIndexParameters().Length == 0)
            {
                var sourceValue = sourceProperty.GetValue(rootModel);
                if (sourceValue is IEnumerable<SelectListItem> sourceItems)
                {
                    return sourceItems.ToList();
                }
            }
        }

        return new List<SelectListItem>();
    }

    private static string GetEnumDisplayName(Type enumType, object value)
    {
        var name = Enum.GetName(enumType, value) ?? value.ToString() ?? string.Empty;
        var field = enumType.GetField(name, BindingFlags.Public | BindingFlags.Static);
        var displayName = field?.GetCustomAttribute<DisplayAttribute>()?.GetName();
        return string.IsNullOrWhiteSpace(displayName) ? name : displayName!;
    }

    private static bool IsRenderableType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (PrimitiveFieldTypes.Contains(underlying) || underlying.IsEnum || IsNumberType(underlying))
        {
            return true;
        }

        if (IsListType(type))
        {
            var itemType = type.IsArray ? type.GetElementType()! : type.GetGenericArguments()[0];
            itemType = Nullable.GetUnderlyingType(itemType) ?? itemType;
            return itemType.IsEnum || itemType == typeof(string) || itemType == typeof(Guid) || IsNumberType(itemType);
        }

        return false;
    }

    private static bool IsNestedModelType(Type type)
    {
        if (type == typeof(string) || type.IsPrimitive || type.IsEnum || IsSelectItemsList(type))
        {
            return false;
        }

        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (underlying.IsPrimitive || underlying.IsEnum || PrimitiveFieldTypes.Contains(underlying) || IsNumberType(underlying))
        {
            return false;
        }

        if (IsListType(type) || typeof(IEnumerable).IsAssignableFrom(type))
        {
            return false;
        }

        return underlying.IsClass || (underlying.IsValueType && !underlying.IsPrimitive);
    }

    private static bool IsListType(Type type)
    {
        if (type == typeof(string))
        {
            return false;
        }

        return type.IsArray || typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static bool IsSelectItemsList(Type type)
    {
        return type == typeof(List<SelectListItem>) ||
               type == typeof(IEnumerable<SelectListItem>) ||
               type == typeof(IList<SelectListItem>) ||
               type == typeof(ICollection<SelectListItem>);
    }

    private static bool IsNumberType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(short) || type == typeof(ushort) ||
               type == typeof(int) || type == typeof(uint) ||
               type == typeof(long) || type == typeof(ulong) ||
               type == typeof(float) || type == typeof(double) ||
               type == typeof(decimal);
    }

    internal static string SanitizeId(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
            {
                builder.Append(ch);
            }
            else if (ch == ']')
            {
                continue;
            }
            else
            {
                builder.Append('_');
            }
        }

        return builder.ToString();
    }
}
