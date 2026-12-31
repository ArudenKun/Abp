using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Mvc.DynamicForms;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.Localization;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectExtending.Modularity;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.ObjectExtending;

/// <summary>
/// MVC 5 HTML helper that renders configured object-extension properties for a module/entity pair.
/// </summary>
public static class AbpExtensionPropertiesHtmlHelper
{
    public static IHtmlString AbpExtensionProperties<TModel>(
        this HtmlHelper<TModel> htmlHelper,
        string moduleName,
        string entityName,
        bool editForm = false,
        string prefix = "ExtraProperties")
    {
        return RenderHtml(htmlHelper, moduleName, entityName, (object?)htmlHelper.ViewData.Model, editForm, prefix);
    }

    public static IHtmlString AbpExtensionProperties(
        this HtmlHelper htmlHelper,
        string moduleName,
        string entityName,
        object? model,
        bool editForm = false,
        string prefix = "ExtraProperties")
    {
        return RenderHtml(htmlHelper, moduleName, entityName, model, editForm, prefix);
    }

    private static IHtmlString RenderHtml(
        HtmlHelper htmlHelper,
        string moduleName,
        string entityName,
        object? modelObject,
        bool editForm,
        string prefix)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(moduleName, nameof(moduleName));
        Check.NotNullOrWhiteSpace(entityName, nameof(entityName));

        if (!ObjectExtensionManager.Instance.Modules().TryGetValue(moduleName, out var moduleConfig))
        {
            return new HtmlString(string.Empty);
        }

        if (!moduleConfig.Entities.TryGetValue(entityName, out var entityConfig))
        {
            return new HtmlString(string.Empty);
        }

        var model = modelObject as IHasExtraProperties;
        var services = GetRequestServices(htmlHelper);
        var builder = new StringBuilder();

        foreach (var property in entityConfig.GetProperties())
        {
            if (!property.IsAvailableToClients)
            {
                continue;
            }

            if (property.Name.EndsWith("_Text", StringComparison.Ordinal))
            {
                var basePropertyName = property.Name.Substring(0, property.Name.Length - "_Text".Length);
                var baseProperty = entityConfig.GetProperties()
                    .FirstOrDefault(item => string.Equals(item.Name, basePropertyName, StringComparison.Ordinal));
                if (baseProperty != null && !string.IsNullOrWhiteSpace(baseProperty.UI.Lookup.Url))
                {
                    continue;
                }
            }

            var formConfig = editForm ? property.UI.OnEditForm : property.UI.OnCreateForm;
            if (!formConfig.IsVisible || !IsPolicySatisfied(property.Policy, services))
            {
                continue;
            }

            var value = model != null && model.ExtraProperties.ContainsKey(property.Name)
                ? model.ExtraProperties[property.Name]
                : property.GetDefaultValue();

            var selectedText = model?.GetProperty(property.Name + "_Text")?.ToString();
            var inputName = $"{prefix}[{property.Name}]";

            builder.AppendLine(
                AbpFormFieldRenderer.Render(
                    CreateDescriptor(property, value, selectedText, inputName, formConfig.IsReadOnly)
                )
            );
        }

        return new HtmlString(builder.ToString());
    }

    private static AbpFormFieldDescriptor CreateDescriptor(
        ExtensionPropertyConfiguration property,
        object? value,
        string? selectedText,
        string inputName,
        bool isReadOnly)
    {
        var type = Nullable.GetUnderlyingType(property.Type) ?? property.Type;
        var attributes = property.Attributes;
        var placeholder = attributes.OfType<PlaceholderAttribute>().FirstOrDefault()?.Text;
        var infoText = attributes.OfType<InputInfoTextAttribute>().FirstOrDefault()?.Text;
        var textArea = attributes.OfType<TextAreaAttribute>().FirstOrDefault();

        var descriptor = new AbpFormFieldDescriptor
        {
            Name = inputName,
            Id = AbpDynamicFormRenderer.SanitizeId(inputName),
            Label = GetDisplayName(property),
            Value = value,
            ValueType = property.Type,
            Required = attributes.OfType<RequiredAttribute>().Any(),
            ReadOnly = isReadOnly,
            RequiredSymbols = false,
            Placeholder = placeholder,
            InfoText = infoText,
            ValidationAttributes = attributes
        };

        var lookup = property.UI.Lookup;
        if (!string.IsNullOrWhiteSpace(lookup.Url))
        {
            var selectedValue = value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
            descriptor.Kind = AbpFormFieldKind.AutoCompleteSelect;
            descriptor.AutoComplete = new AbpAutoCompleteFieldOptions
            {
                ApiUrl = lookup.Url,
                ItemsPropertyName = lookup.ResultListPropertyName,
                DisplayPropertyName = lookup.DisplayPropertyName,
                ValuePropertyName = lookup.ValuePropertyName,
                FilterParamName = lookup.FilterParamName,
                SelectedItemName = selectedText,
                SelectedItemValue = selectedValue,
                Placeholder = descriptor.Label
            };
            return descriptor;
        }

        if (type == typeof(bool))
        {
            descriptor.Kind = AbpFormFieldKind.Checkbox;
            return descriptor;
        }

        if (type.IsEnum)
        {
            descriptor.Kind = AbpFormFieldKind.Select;
            descriptor.SelectItems = GetEnumSelectItems(type);
            return descriptor;
        }

        if (IsNumber(type))
        {
            descriptor.Kind = AbpFormFieldKind.Input;
            descriptor.InputType = "number";
            return descriptor;
        }

        if (type == typeof(string))
        {
            var inputType = AbpFormFieldRenderer.GetInputType(type, attributes);
            if (textArea != null || inputType == "textarea")
            {
                descriptor.Kind = AbpFormFieldKind.TextArea;
                descriptor.Rows = textArea?.Rows ?? 3;
            }
            else if (attributes.OfType<DatePickerAttribute>().Any())
            {
                descriptor.Kind = AbpFormFieldKind.DatePicker;
                descriptor.InputType = "date";
                descriptor.IsDatePicker = true;
            }
            else
            {
                descriptor.Kind = AbpFormFieldKind.Input;
                descriptor.InputType = inputType;
            }

            return descriptor;
        }

        if (type == typeof(DateTime) || type == typeof(DateTimeOffset))
        {
            var dataType = attributes
                .OfType<DataTypeAttribute>()
                .FirstOrDefault()?.DataType;
            descriptor.Kind = AbpFormFieldKind.DatePicker;
            descriptor.InputType = dataType == DataType.DateTime ? "datetime-local" : "date";
            descriptor.IsDatePicker = true;
            return descriptor;
        }

        if (type == typeof(Guid))
        {
            descriptor.Kind = AbpFormFieldKind.Input;
            descriptor.InputType = "text";
            return descriptor;
        }

        if (type == typeof(TimeSpan))
        {
            descriptor.Kind = AbpFormFieldKind.Input;
            descriptor.InputType = "time";
            return descriptor;
        }

        descriptor.Kind = AbpFormFieldKind.TextArea;
        descriptor.Rows = 3;
        descriptor.Value = value == null ? string.Empty : Newtonsoft.Json.JsonConvert.SerializeObject(value);
        return descriptor;
    }

    private static List<SelectListItem> GetEnumSelectItems(Type enumType)
    {
        return Enum.GetValues(enumType)
            .Cast<object>()
            .Select(value => new SelectListItem
            {
                Value = Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                Text = Enum.GetName(enumType, value) ?? value.ToString()
            })
            .ToList();
    }

    private static string GetDisplayName(ExtensionPropertyConfiguration property)
    {
        if (property.DisplayName is FixedLocalizableString fixedLocalizableString)
        {
            return fixedLocalizableString.Value;
        }

        if (property.DisplayName is LocalizableString localizableString &&
            !string.IsNullOrWhiteSpace(localizableString.Name))
        {
            return localizableString.Name;
        }

        return property.Name;
    }

    private static bool IsNumber(Type type)
    {
        return type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(short) || type == typeof(ushort) ||
               type == typeof(int) || type == typeof(uint) ||
               type == typeof(long) || type == typeof(ulong) ||
               type == typeof(float) || type == typeof(double) ||
               type == typeof(decimal);
    }

    private static bool IsPolicySatisfied(
        ExtensionPropertyPolicyConfiguration policy,
        IServiceProvider? services)
    {
        if (services == null)
        {
            return true;
        }

        if (!CheckPolicy(
                policy.GlobalFeatures.Features,
                policy.GlobalFeatures.RequiresAll,
                name => GlobalFeatureManager.Instance.GetEnabledFeatureNames().Contains(name, StringComparer.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!CheckPolicy(
                policy.Features.Features,
                policy.Features.RequiresAll,
                name =>
                {
                    var checker = services.GetService<IFeatureChecker>();
                    return checker != null &&
                           AsyncHelper.RunSync(() => checker.IsEnabledAsync(name));
                }))
        {
            return false;
        }

        return CheckPolicy(
            policy.Permissions.PermissionNames,
            policy.Permissions.RequiresAll,
            name =>
            {
                var checker = services.GetService<IPermissionChecker>();
                return checker != null &&
                       AsyncHelper.RunSync(() => checker.IsGrantedAsync(name));
            });
    }

    private static bool CheckPolicy(string[]? names, bool requiresAll, Func<string, bool> check)
    {
        if (names == null || names.Length == 0)
        {
            return true;
        }

        var hasAny = false;
        foreach (var name in names)
        {
            var result = check(name);
            if (!result && requiresAll)
            {
                return false;
            }

            if (result)
            {
                hasAny = true;
                if (!requiresAll)
                {
                    break;
                }
            }
        }

        return requiresAll ? true : hasAny;
    }

    private static IServiceProvider? GetRequestServices(HtmlHelper htmlHelper)
    {
        try
        {
            var httpContext = System.Web.HttpContext.Current;
            return httpContext?.GetOwinContext().GetAbpRequestServices();
        }
        catch
        {
            return null;
        }
    }
}
