using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core.Mapping;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.Entity.Core.Objects;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Volo.Abp.EntityFramework;

internal sealed class BulkTableMapping
{
    private static readonly ConcurrentDictionary<Type, ConcurrentDictionary<Type, BulkTableMapping>> Cache =
        new ConcurrentDictionary<Type, ConcurrentDictionary<Type, BulkTableMapping>>();

    public Type EntityType { get; }

    public string Schema { get; }

    public string TableName { get; }

    public string QualifiedTableName => $"[{Escape(Schema)}].[{Escape(TableName)}]";

    public IReadOnlyList<BulkColumnMapping> Columns { get; }

    public IReadOnlyList<BulkColumnMapping> KeyColumns { get; }

    public IReadOnlyList<BulkConditionMapping> Conditions { get; }

    public bool HasIdentity => Columns.Any(c => c.IsStoreGeneratedIdentity);

    public bool HasComputed => Columns.Any(c => c.IsStoreGeneratedComputed);

    private BulkTableMapping(
        Type entityType,
        string schema,
        string tableName,
        IReadOnlyList<BulkColumnMapping> columns,
        IReadOnlyList<BulkColumnMapping> keyColumns,
        IReadOnlyList<BulkConditionMapping> conditions)
    {
        EntityType = entityType;
        Schema = schema;
        TableName = tableName;
        Columns = columns;
        KeyColumns = keyColumns;
        Conditions = conditions;
    }

    public static BulkTableMapping Get(DbContext context, Type entityType)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(entityType, nameof(entityType));

        var contextCache = Cache.GetOrAdd(
            context.GetType(),
            _ => new ConcurrentDictionary<Type, BulkTableMapping>()
        );

        return contextCache.GetOrAdd(entityType, type => Create(context, type));
    }

    private static BulkTableMapping Create(DbContext context, Type requestedType)
    {
        var clrType = ObjectContext.GetObjectType(requestedType);
        var objectContext = ((IObjectContextAdapter)context).ObjectContext;
        var metadata = objectContext.MetadataWorkspace;
        var objectItemCollection = (ObjectItemCollection)metadata.GetItemCollection(DataSpace.OSpace);

        var edmEntityType = metadata
            .GetItems<EntityType>(DataSpace.OSpace)
            .SingleOrDefault(e => objectItemCollection.GetClrType(e) == clrType);

        if (edmEntityType == null)
        {
            throw new NotSupportedException(
                $"Could not find an Entity Framework entity type for '{clrType.FullName}'."
            );
        }

        var entityContainer = metadata.GetItems<EntityContainer>(DataSpace.CSpace).Single();
        var entitySet = entityContainer.EntitySets.SingleOrDefault(s =>
            s.ElementType.Name == edmEntityType.Name ||
            (edmEntityType.BaseType != null && s.ElementType.Name == edmEntityType.BaseType.Name)
        );

        if (entitySet == null)
        {
            throw new NotSupportedException(
                $"Could not find an Entity Framework entity set for '{clrType.FullName}'."
            );
        }

        var entityContainerMapping = metadata
            .GetItems<EntityContainerMapping>(DataSpace.CSSpace)
            .Single();

        var entitySetMapping = entityContainerMapping.EntitySetMappings.SingleOrDefault(m =>
            m.EntitySet == entitySet
        );

        if (entitySetMapping == null)
        {
            throw new NotSupportedException(
                $"Could not find a storage mapping for entity set '{entitySet.Name}'."
            );
        }

        var entityTypeMappings = entitySetMapping
            .EntityTypeMappings.Where(m =>
                m.EntityType == null || m.EntityType.Name == edmEntityType.Name
            )
            .ToList();

        if (entityTypeMappings.Count == 0)
        {
            throw new NotSupportedException(
                $"Could not find an entity type mapping for '{clrType.FullName}'."
            );
        }

        var storeEntitySets = entityTypeMappings
            .SelectMany(m => m.Fragments)
            .Select(f => f.StoreEntitySet)
            .Distinct()
            .ToList();

        if (storeEntitySets.Count != 1)
        {
            throw new NotSupportedException(
                "Bulk operations do not support entity mappings that span multiple tables (for example table-per-type inheritance)."
            );
        }

        var storeEntitySet = storeEntitySets[0];
        var schema = (string?)storeEntitySet.MetadataProperties["Schema"].Value
                     ?? storeEntitySet.Schema;
        if (string.IsNullOrWhiteSpace(schema))
        {
            schema = "dbo";
        }

        var tableName = (string?)storeEntitySet.MetadataProperties["Table"].Value
                        ?? storeEntitySet.Name;

        var columns = new List<BulkColumnMapping>();
        var conditions = new List<BulkConditionMapping>();

        foreach (var entityTypeMapping in entityTypeMappings)
        {
            foreach (var fragment in entityTypeMapping.Fragments)
            {
                foreach (var propertyMapping in fragment.PropertyMappings.OfType<ScalarPropertyMapping>())
                {
                    if (columns.Any(c => c.ColumnName == propertyMapping.Column.Name))
                    {
                        continue;
                    }

                    var property = clrType.GetProperty(
                        propertyMapping.Property.Name,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                    );

                    if (property == null)
                    {
                        throw new NotSupportedException(
                            $"Could not find CLR property '{propertyMapping.Property.Name}' on '{clrType.FullName}' for bulk operations."
                        );
                    }

                    columns.Add(
                        new BulkColumnMapping(
                            clrType,
                            property,
                            propertyMapping.Column.Name,
                            propertyMapping.Column.IsStoreGeneratedIdentity,
                            propertyMapping.Column.IsStoreGeneratedComputed
                        )
                    );
                }

                foreach (var condition in fragment.Conditions)
                {
                    if (conditions.Any(c => c.ColumnName == condition.Column.Name))
                    {
                        continue;
                    }

                    conditions.Add(
                        new BulkConditionMapping(
                            condition.Column.Name,
                            GetConditionValue(condition)
                        )
                    );
                }
            }
        }

        if (columns.Count == 0)
        {
            throw new NotSupportedException(
                $"Entity '{clrType.FullName}' does not have any mapped scalar columns for bulk operations."
            );
        }

        var keyPropertyNames = new HashSet<string>(
            entitySet.ElementType.KeyMembers.Select(k => k.Name),
            StringComparer.Ordinal
        );

        var keyColumns = columns
            .Where(c => keyPropertyNames.Contains(c.PropertyName))
            .ToList();

        if (keyColumns.Count == 0)
        {
            throw new NotSupportedException(
                $"Entity '{clrType.FullName}' does not have mapped primary key columns for bulk operations."
            );
        }

        return new BulkTableMapping(
            clrType,
            schema,
            tableName,
            columns,
            keyColumns,
            conditions
        );
    }

    private static object? GetConditionValue(ConditionPropertyMapping condition)
    {
        var type = condition.GetType();
        var valueProperty = type.GetProperty(
            "Value",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );
        if (valueProperty != null)
        {
            return valueProperty.GetValue(condition, null);
        }

        var valueField = type.GetField(
            "Value",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        ) ?? type.GetField(
            "_value",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        return valueField?.GetValue(condition);
    }

    internal static string Escape(string identifier)
    {
        return identifier.Replace("]", "]]");
    }
}

internal sealed class BulkColumnMapping
{
    public string PropertyName { get; }

    public Type PropertyType { get; }

    public string ColumnName { get; }

    public bool IsStoreGeneratedIdentity { get; }

    public bool IsStoreGeneratedComputed { get; }

    public bool IsStoreGenerated => IsStoreGeneratedIdentity || IsStoreGeneratedComputed;

    public Func<object, object?> Getter { get; }

    public Action<object, object?>? Setter { get; }

    public BulkColumnMapping(
        Type clrType,
        PropertyInfo property,
        string columnName,
        bool isStoreGeneratedIdentity,
        bool isStoreGeneratedComputed)
    {
        PropertyName = property.Name;
        PropertyType = property.PropertyType;
        ColumnName = columnName;
        IsStoreGeneratedIdentity = isStoreGeneratedIdentity;
        IsStoreGeneratedComputed = isStoreGeneratedComputed;

        var entityParameter = Expression.Parameter(typeof(object), "entity");
        var typedEntity = Expression.Convert(entityParameter, clrType);
        var propertyAccess = Expression.Property(typedEntity, property);
        var boxedProperty = Expression.Convert(propertyAccess, typeof(object));
        Getter = Expression
            .Lambda<Func<object, object?>>(boxedProperty, entityParameter)
            .Compile();

        if (property.CanWrite)
        {
            var valueParameter = Expression.Parameter(typeof(object), "value");
            var convertedValue = Expression.Convert(valueParameter, property.PropertyType);
            var assignment = Expression.Assign(propertyAccess, convertedValue);
            Setter = Expression
                .Lambda<Action<object, object?>>(
                    assignment,
                    entityParameter,
                    valueParameter
                )
                .Compile();
        }
    }
}

internal sealed class BulkConditionMapping
{
    public string ColumnName { get; }

    public object? Value { get; }

    public BulkConditionMapping(string columnName, object? value)
    {
        ColumnName = columnName;
        Value = value;
    }
}
