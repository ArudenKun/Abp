using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions.Internals;

internal static class TypedExpressionModelStateResolver
{
    public static string GetModelStateKey(LambdaExpression expression)
    {
        if (expression == null)
        {
            throw new ArgumentNullException(nameof(expression));
        }

        var body = Unwrap(expression.Body);
        if (!IsPropertyOrIndexerExpression(body))
        {
            throw new ArgumentOutOfRangeException(
                nameof(expression),
                "Expression should refer to a property or an indexer."
            );
        }

        return BuildKey(body);
    }

    private static Expression Unwrap(Expression expression)
    {
        while (expression is UnaryExpression unaryExpression &&
               (unaryExpression.NodeType == ExpressionType.Convert ||
                unaryExpression.NodeType == ExpressionType.ConvertChecked))
        {
            expression = unaryExpression.Operand;
        }

        return expression;
    }

    private static bool IsPropertyOrIndexerExpression(Expression expression)
    {
        expression = Unwrap(expression);

        return expression switch
        {
            MemberExpression memberExpression => memberExpression.Member is PropertyInfo,
            MethodCallExpression methodCallExpression => IsSingleArgumentIndexer(methodCallExpression),
            _ => false
        };
    }

    private static bool IsSingleArgumentIndexer(MethodCallExpression? methodCallExpression)
    {
        if (methodCallExpression == null || methodCallExpression.Arguments.Count != 1)
        {
            return false;
        }

        var declaringType = methodCallExpression.Method.DeclaringType;
        if (declaringType == null)
        {
            return false;
        }

        foreach (var member in declaringType.GetDefaultMembers())
        {
            if (member is PropertyInfo property && property.GetMethod == methodCallExpression.Method)
            {
                return true;
            }
        }

        return false;
    }

    private static string BuildKey(Expression expression)
    {
        expression = Unwrap(expression);

        switch (expression)
        {
            case ParameterExpression:
                return string.Empty;

            case MemberExpression memberExpression:
            {
                if (memberExpression.Member is not PropertyInfo)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(expression),
                        "Expression should refer to a property or an indexer."
                    );
                }

                var parent = memberExpression.Expression == null
                    ? string.Empty
                    : BuildKey(memberExpression.Expression);
                return string.IsNullOrEmpty(parent)
                    ? memberExpression.Member.Name
                    : parent + "." + memberExpression.Member.Name;
            }

            case MethodCallExpression methodCallExpression when IsSingleArgumentIndexer(methodCallExpression):
            {
                var indexValue = TypedExpressionArgumentEvaluator.GetArgumentValue(methodCallExpression.Arguments[0]);
                var indexText = Convert.ToString(indexValue, CultureInfo.InvariantCulture) ?? string.Empty;

                if (methodCallExpression.Object is MemberExpression ownerMember &&
                    ownerMember.Member is PropertyInfo)
                {
                    var ownerKey = ownerMember.Expression == null
                        ? string.Empty
                        : BuildKey(ownerMember.Expression);
                    var prefix = string.IsNullOrEmpty(ownerKey)
                        ? ownerMember.Member.Name
                        : ownerKey + "." + ownerMember.Member.Name;
                    return prefix + "[" + indexText + "]";
                }

                var indexerName = GetIndexerPropertyName(methodCallExpression.Method) ?? "Item";
                return indexerName + "[" + indexText + "]";
            }

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(expression),
                    "Expression should refer to a property or an indexer."
                );
        }
    }

    private static string? GetIndexerPropertyName(MethodInfo getterMethod)
    {
        var declaringType = getterMethod.DeclaringType;
        if (declaringType == null)
        {
            return null;
        }

        foreach (var member in declaringType.GetDefaultMembers())
        {
            if (member is PropertyInfo property && property.GetMethod == getterMethod)
            {
                return property.Name;
            }
        }

        return null;
    }
}
