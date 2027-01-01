using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace Volo.Abp.EntityFramework;

internal sealed class BulkColumnSelection
{
    public HashSet<string>? Include { get; set; }

    public HashSet<string>? Ignore { get; set; }

    public HashSet<string>? Match { get; set; }

    public HashSet<string>? IgnoreOnInsert { get; set; }

    public HashSet<string>? IgnoreOnUpdate { get; set; }

    public static BulkColumnSelection Create<TEntity>(
        Expression<Func<TEntity, object?>>? include = null,
        Expression<Func<TEntity, object?>>? ignore = null,
        Expression<Func<TEntity, object?>>? match = null,
        Expression<Func<TEntity, object?>>? ignoreOnInsert = null,
        Expression<Func<TEntity, object?>>? ignoreOnUpdate = null)
        where TEntity : class
    {
        return new BulkColumnSelection
        {
            Include = GetPropertyNames(include),
            Ignore = GetPropertyNames(ignore),
            Match = GetPropertyNames(match),
            IgnoreOnInsert = GetPropertyNames(ignoreOnInsert),
            IgnoreOnUpdate = GetPropertyNames(ignoreOnUpdate),
        };
    }

    public static HashSet<string>? GetPropertyNames<TEntity>(
        Expression<Func<TEntity, object?>>? expression)
    {
        if (expression == null)
        {
            return null;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        CollectPropertyNames(expression.Body, names);
        if (names.Count == 0)
        {
            throw new AbpException(
                "A column selection expression must select one or more entity properties."
            );
        }

        return names;
    }

    private static void CollectPropertyNames(Expression expression, HashSet<string> names)
    {
        if (expression is UnaryExpression unary &&
            unary.NodeType == ExpressionType.Convert)
        {
            CollectPropertyNames(unary.Operand, names);
            return;
        }

        if (expression is NewExpression newExpression)
        {
            foreach (var argument in newExpression.Arguments)
            {
                CollectPropertyNames(argument, names);
            }

            return;
        }

        if (expression is MemberInitExpression memberInit)
        {
            foreach (var binding in memberInit.Bindings)
            {
                if (binding is MemberAssignment assignment)
                {
                    CollectPropertyNames(assignment.Expression, names);
                }
            }

            return;
        }

        if (expression is NewArrayExpression newArray)
        {
            foreach (var item in newArray.Expressions)
            {
                CollectPropertyNames(item, names);
            }

            return;
        }

        if (expression is MemberExpression memberExpression &&
            (memberExpression.Member is PropertyInfo || memberExpression.Member is FieldInfo))
        {
            names.Add(memberExpression.Member.Name);
            return;
        }

        throw new AbpException(
            "Unsupported column selection expression. Select a property or an anonymous object of properties, for example 'x => new { x.Name, x.Description }'."
        );
    }
}
