using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Reflection;

namespace Volo.Abp.AspNet.ObjectExtending;

public static class ExtraPropertiesJsonHelper
{
    public static string? Serialize(IHasExtraProperties entity)
    {
        if (entity.ExtraProperties.Count == 0)
        {
            return null;
        }

        var dictionary = new Dictionary<string, object?>();
        foreach (var item in entity.ExtraProperties)
        {
            dictionary[item.Key] = NormalizeValue(item.Value);
        }

        return JsonConvert.SerializeObject(dictionary);
    }

    public static ExtraPropertyDictionary Deserialize(Type entityType, string json)
    {
        var dictionary = JsonConvert.DeserializeObject<ExtraPropertyDictionary>(json)
                         ?? new ExtraPropertyDictionary();

        var extensionInfo = ObjectExtensionManager.Instance.GetOrNull(entityType);
        var result = new ExtraPropertyDictionary();

        foreach (var item in dictionary)
        {
            var propertyInfo = extensionInfo?.GetPropertyOrNull(item.Key);
            try
            {
                result[item.Key] = propertyInfo != null
                    ? ConvertToType(item.Value, propertyInfo.Type)
                    : NormalizeValue(item.Value);
            }
            catch
            {
                result[item.Key] = NormalizeValue(item.Value);
            }
        }

        return result;
    }

    private static object? NormalizeValue(object? value)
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

    private static object? ConvertToType(object? value, Type targetType)
    {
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
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        if (type.IsEnum)
        {
            return value is string name
                ? Enum.Parse(type, name, ignoreCase: true)
                : Enum.ToObject(type, Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture));
        }

        if (type == typeof(Guid))
        {
            return Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!);
        }

        if (type == typeof(bool) && value is string boolString)
        {
            if (bool.TryParse(boolString, out var parsed))
            {
                return parsed;
            }
        }

        if (type == typeof(DateTimeOffset))
        {
            return value is DateTimeOffset dto
                ? dto
                : DateTimeOffset.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        if (type == typeof(DateTime))
        {
            return value is DateTime dateTime
                ? dateTime
                : DateTime.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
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

        return JsonConvert.DeserializeObject(JsonConvert.SerializeObject(value), targetType);
    }
}
