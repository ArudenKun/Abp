using System;
using System.Collections.Concurrent;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.ModelConfiguration.Conventions;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.EntityFramework;

/// <summary>
/// Marks mapped ConcurrencyStamp properties as optimistic concurrency tokens for entities
/// implementing <see cref="IHasConcurrencyStamp"/>.
/// Applying this as a model convention skips properties that a DbContext explicitly ignores.
/// </summary>
internal sealed class AbpConcurrencyStampConvention : IConceptualModelConvention<EdmProperty>
{
    private const string ConcurrencyStampPropertyName = "ConcurrencyStamp";
    private static readonly ConcurrentDictionary<string, bool> ImplementsConcurrencyStampCache = new();

    public void Apply(EdmProperty item, DbModel model)
    {
        if (item.DeclaringType is not EntityType entityType ||
            !string.Equals(item.Name, ConcurrencyStampPropertyName, StringComparison.Ordinal) ||
            item.ConcurrencyMode != ConcurrencyMode.None)
        {
            return;
        }

        var fullName = string.IsNullOrEmpty(entityType.NamespaceName)
            ? entityType.Name
            : entityType.NamespaceName + "." + entityType.Name;

        if (!ImplementsConcurrencyStampCache.GetOrAdd(fullName, ImplementsConcurrencyStamp))
        {
            return;
        }

        item.ConcurrencyMode = ConcurrencyMode.Fixed;
    }

    private static bool ImplementsConcurrencyStamp(string fullName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type? type;
            try
            {
                type = assembly.GetType(fullName, throwOnError: false);
            }
            catch
            {
                continue;
            }

            if (type != null)
            {
                return typeof(IHasConcurrencyStamp).IsAssignableFrom(type);
            }
        }

        return false;
    }
}
