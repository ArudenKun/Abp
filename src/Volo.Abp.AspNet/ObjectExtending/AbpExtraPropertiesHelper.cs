using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Volo.Abp.Data;
using Volo.Abp.DynamicProxy;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Reflection;

namespace Volo.Abp.AspNet.ObjectExtending;

/// <summary>
/// Shared helpers for normalizing and converting values stored in
/// <see cref="IHasExtraProperties.ExtraProperties"/>.
/// </summary>
public static class AbpExtraPropertiesHelper
{
    public static void NormalizeAndConvert(
        IHasExtraProperties target,
        Type? extensibleObjectType = null,
        Action<string, string>? addError = null)
    {
        Check.NotNull(target, nameof(target));
        Check.NotNull(target.ExtraProperties, nameof(target.ExtraProperties));

        var actualType = extensibleObjectType ?? ProxyHelper.UnProxy(target).GetType();
        var extensionInfo = ObjectExtensionManager.Instance.GetOrNull(actualType);

        var keys = new List<string>(target.ExtraProperties.Keys);
        foreach (var key in keys)
        {
            var value = target.ExtraProperties[key];
            var propertyInfo = extensionInfo?.GetPropertyOrNull(key);

            try
            {
                target.ExtraProperties[key] = propertyInfo != null
                    ? ConvertToType(value, propertyInfo.Type)
                    : NormalizeValue(value);
            }
            catch (Exception ex)
            {
                addError?.Invoke(
                    $"ExtraProperties[{key}]",
                    $"The value of '{key}' is not a valid {propertyInfo?.Type.Name ?? "value"}: {ex.Message}"
                );
            }
        }
    }

    public static object? NormalizeValue(object? value)
    {
        if (value == null)
        {
            return null;
        }

        if (value is JValue jValue)
        {
            return jValue.Value;
        }

        if (value is JArray jArray)
        {
            var list = new List<object?>();
            foreach (var item in jArray)
            {
                list.Add(NormalizeValue(item));
            }

            return list;
        }

        if (value is JObject jObject)
        {
            var dictionary = new Dictionary<string, object?>();
            foreach (var property in jObject.Properties())
            {
                dictionary[property.Name] = NormalizeValue(property.Value);
            }

            return dictionary;
        }

        return value;
    }

    public static object? ConvertToType(object? value, Type targetType)
    {
        Check.NotNull(targetType, nameof(targetType));

        value = NormalizeValue(value);

        if (value == null)
        {
            return targetType.IsValueType && Nullable.GetUnderlyingType(targetType) == null
                ? Activator.CreateInstance(targetType)
                : null;
        }

        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }

        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (type == typeof(string))
        {
            return value is string stringValue
                ? stringValue
                : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        if (type.IsEnum)
        {
            if (value is string enumName)
            {
                return Enum.Parse(type, enumName, ignoreCase: true);
            }

            return Enum.ToObject(type, Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture));
        }

        if (type == typeof(Guid))
        {
            return value is Guid guid ? guid : Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!);
        }

        if (type == typeof(bool))
        {
            if (value is string boolString)
            {
                if (bool.TryParse(boolString, out var parsed))
                {
                    return parsed;
                }

                if (boolString == "1" || boolString.Equals("on", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (boolString == "0" || boolString.Equals("off", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }

        if (type == typeof(DateTimeOffset))
        {
            if (value is DateTimeOffset dto)
            {
                return dto;
            }

            return DateTimeOffset.Parse(
                Convert.ToString(value, CultureInfo.InvariantCulture)!,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind
            );
        }

        if (type == typeof(DateTime))
        {
            if (value is DateTime dateTime)
            {
                return dateTime;
            }

            return DateTime.Parse(
                Convert.ToString(value, CultureInfo.InvariantCulture)!,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind
            );
        }

        if (type == typeof(TimeSpan))
        {
            return value is TimeSpan timeSpan
                ? timeSpan
                : TimeSpan.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
        }

        if (value is string stringInput && TypeHelper.IsPrimitiveExtended(type, includeEnums: true))
        {
            return TypeHelper.ConvertFromString(type, stringInput);
        }

        if (TypeHelper.IsPrimitiveExtended(type, includeEnums: true))
        {
            if (value is IConvertible)
            {
                return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
            }

            return TypeDescriptor.GetConverter(type).ConvertFromInvariantString(
                Convert.ToString(value, CultureInfo.InvariantCulture)!
            );
        }

        if (value is string json)
        {
            return JsonConvert.DeserializeObject(json, targetType);
        }

        var jsonText = JsonConvert.SerializeObject(value);
        return JsonConvert.DeserializeObject(jsonText, targetType);
    }
}
