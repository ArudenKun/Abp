using System;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.ModelConfiguration.Conventions;

namespace Volo.Abp.EntityFramework.DataFilters;

/// <summary>
/// Removes DynamicFilters annotations from the store (database) model.
/// DynamicFilters needs these annotations on the conceptual model at query time,
/// but they are implementation details and must not participate in EF6 migration
/// model comparison.
/// </summary>
internal sealed class AbpDataFilterStoreModelConvention : IStoreModelConvention<EntityType>
{
    private const string AnnotationMarker = "customannotation:DynamicFilter_";

    public void Apply(EntityType item, DbModel model)
    {
        for (var i = item.MetadataProperties.Count - 1; i >= 0; i--)
        {
            var name = item.MetadataProperties[i].Name;
            if (name.IndexOf(AnnotationMarker, StringComparison.Ordinal) >= 0)
            {
                item.RemoveAnnotation(name);
            }
        }
    }
}
