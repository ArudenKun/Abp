using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace Volo.Abp.AspNet.Mvc.ObjectExtending;

/// <summary>
/// Binds form/query keys such as <c>ExtraProperties[Isbn]</c> to an
/// <see cref="ExtraPropertyDictionary"/> and converts values using extension-property metadata.
/// </summary>
public class AbpExtraPropertiesDictionaryModelBinder : IModelBinder
{
    public virtual object BindModel(ControllerContext controllerContext, ModelBindingContext bindingContext)
    {
        Check.NotNull(controllerContext, nameof(controllerContext));
        Check.NotNull(bindingContext, nameof(bindingContext));

        var model = new ExtraPropertyDictionary();
        var prefix = bindingContext.ModelName ?? string.Empty;
        var containerType = bindingContext.ModelMetadata?.ContainerType;
        var extensionInfo = containerType == null
            ? null
            : ObjectExtensionManager.Instance.GetOrNull(containerType);

        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (extensionInfo != null)
        {
            foreach (var property in extensionInfo.GetProperties())
            {
                keys.Add(property.Name);
            }
        }

        var request = controllerContext.HttpContext?.Request;
        if (request != null)
        {
            AddRequestKeys(request.Form, prefix, keys);
            AddRequestKeys(request.QueryString, prefix, keys);
        }

        foreach (var key in keys)
        {
            var fullKey = string.IsNullOrEmpty(prefix) ? key : $"{prefix}[{key}]";
            var valueProviderResult = bindingContext.ValueProvider.GetValue(fullKey);
            if (valueProviderResult == null)
            {
                continue;
            }

            bindingContext.ModelState.SetModelValue(fullKey, valueProviderResult);

            var rawValue = GetRawValue(valueProviderResult);
            var propertyInfo = extensionInfo?.GetPropertyOrNull(key);
            var targetType = propertyInfo?.Type;

            try
            {
                object? converted;
                if (targetType == null)
                {
                    converted = rawValue;
                }
                else if (string.IsNullOrWhiteSpace(rawValue))
                {
                    converted = targetType == typeof(string)
                        ? rawValue
                        : targetType.IsValueType && Nullable.GetUnderlyingType(targetType) == null
                            ? Activator.CreateInstance(targetType)
                            : null;
                }
                else
                {
                    converted = AbpExtraPropertiesHelper.ConvertToType(rawValue, targetType);
                }

                model[key] = converted;
            }
            catch (Exception ex)
            {
                bindingContext.ModelState.AddModelError(
                    fullKey,
                    $"The value of '{key}' is not valid: {ex.Message}"
                );
            }
        }

        return model;
    }

    private static void AddRequestKeys(
        System.Collections.Specialized.NameValueCollection? collection,
        string prefix,
        HashSet<string> keys)
    {
        if (collection == null)
        {
            return;
        }

        var start = string.IsNullOrEmpty(prefix) ? "ExtraProperties[" : prefix + "[";
        foreach (var rawKey in collection.AllKeys)
        {
            if (string.IsNullOrEmpty(rawKey))
            {
                continue;
            }

            var startIndex = rawKey.IndexOf("ExtraProperties[", StringComparison.Ordinal);
            string? propertyName = null;
            if (startIndex >= 0)
            {
                var nameStart = startIndex + "ExtraProperties[".Length;
                var end = rawKey.IndexOf(']', nameStart);
                if (end > nameStart)
                {
                    propertyName = rawKey.Substring(nameStart, end - nameStart);
                }
            }
            else if (rawKey.StartsWith(start, StringComparison.Ordinal) && rawKey.EndsWith("]", StringComparison.Ordinal))
            {
                propertyName = rawKey.Substring(start.Length, rawKey.Length - start.Length - 1);
            }

            if (!string.IsNullOrWhiteSpace(propertyName))
            {
                keys.Add(propertyName!);
            }
        }
    }

    private static string? GetRawValue(ValueProviderResult result)
    {
        if (result.RawValue is string[] values && values.Length > 0)
        {
            return values[0];
        }

        return result.AttemptedValue;
    }
}
