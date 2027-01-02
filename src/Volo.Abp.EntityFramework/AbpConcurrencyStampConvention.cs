using System;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.ModelConfiguration.Conventions;

namespace Volo.Abp.EntityFramework;

/// <summary>
/// Marks mapped ConcurrencyStamp properties as optimistic concurrency tokens.
/// Applying this as a model convention skips properties that a DbContext explicitly ignores.
/// </summary>
internal sealed class AbpConcurrencyStampConvention : IConceptualModelConvention<EdmProperty>
{
    private const string ConcurrencyStampPropertyName = "ConcurrencyStamp";

    public void Apply(EdmProperty item, DbModel model)
    {
        if (item.DeclaringType is EntityType &&
            string.Equals(item.Name, ConcurrencyStampPropertyName, StringComparison.Ordinal) &&
            item.ConcurrencyMode == ConcurrencyMode.None)
        {
            item.ConcurrencyMode = ConcurrencyMode.Fixed;
        }
    }
}
