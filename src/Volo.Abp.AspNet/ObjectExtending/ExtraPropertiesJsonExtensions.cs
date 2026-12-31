using System;
using Volo.Abp.Data;
using Volo.Abp.DynamicProxy;
using Volo.Abp.ObjectExtending;

namespace Volo.Abp.AspNet.ObjectExtending;

/// <summary>
/// Hydrates <see cref="IHasExtraProperties.ExtraProperties"/> from the JSON column used by EF6.
/// Entity <c>ExtraPropertiesJson</c> setters should call this method so EF6 materialization
/// (which invokes the mapped property setter) restores extra properties automatically.
/// </summary>
public static class ExtraPropertiesJsonExtensions
{
    public static void LoadExtraPropertiesFromJson(
        this IHasExtraProperties entity,
        string? json)
    {
        Check.NotNull(entity, nameof(entity));

        var entityType = ProxyHelper.UnProxy(entity).GetType();

        if (string.IsNullOrWhiteSpace(json))
        {
            entity.SetDefaultsForExtraProperties(entityType);
            return;
        }

        var stored = ExtraPropertiesJsonHelper.Deserialize(entityType, json!);
        entity.ExtraProperties.Clear();
        foreach (var item in stored)
        {
            entity.ExtraProperties[item.Key] = item.Value;
        }

        entity.SetDefaultsForExtraProperties(entityType);
    }
}
