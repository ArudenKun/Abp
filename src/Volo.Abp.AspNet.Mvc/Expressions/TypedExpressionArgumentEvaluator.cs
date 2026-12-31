using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace Volo.Abp.AspNet.Mvc.Expressions.Internals;

internal static class TypedExpressionArgumentEvaluator
{
    public static object? GetArgumentValue(Expression argumentExpression)
    {
        if (argumentExpression == null)
        {
            throw new ArgumentNullException(nameof(argumentExpression));
        }

        if (TryEvaluate(argumentExpression, out var value))
        {
            return value;
        }

        var boxedExpression = Expression.Convert(argumentExpression, typeof(object));
        return Expression.Lambda<Func<object?>>(boxedExpression).Compile().Invoke();
    }

    private static bool TryEvaluate(Expression expression, out object? value)
    {
        switch (expression)
        {
            case ConstantExpression constant:
                value = constant.Value;
                return true;

            case MemberExpression member:
                return TryEvaluateMember(member, out value);

            case UnaryExpression unary when unary.NodeType == ExpressionType.Convert ||
                                             unary.NodeType == ExpressionType.ConvertChecked:
                if (!TryEvaluate(unary.Operand, out var operand))
                {
                    value = null;
                    return false;
                }

                if (operand == null)
                {
                    if (unary.Type.IsValueType && Nullable.GetUnderlyingType(unary.Type) == null)
                    {
                        value = null;
                        return false;
                    }

                    value = null;
                    return true;
                }

                try
                {
                    value = ConvertToType(operand, unary.Type);
                    return true;
                }
                catch
                {
                    value = null;
                    return false;
                }

            case UnaryExpression unary when unary.NodeType == ExpressionType.TypeAs:
                if (!TryEvaluate(unary.Operand, out var typeAsOperand))
                {
                    value = null;
                    return false;
                }

                value = typeAsOperand != null && unary.Type.IsInstanceOfType(typeAsOperand) ? typeAsOperand : null;
                return true;

            default:
                value = null;
                return false;
        }
    }

    private static bool TryEvaluateMember(MemberExpression member, out object? value)
    {
        value = null;
        object? target = null;

        if (member.Expression != null && !TryEvaluate(member.Expression, out target))
        {
            return false;
        }

        if (member.Member is FieldInfo field)
        {
            if (!field.IsStatic && target == null)
            {
                return false;
            }

            value = field.GetValue(target);
            return true;
        }

        if (member.Member is PropertyInfo property)
        {
            if (property.GetMethod == null)
            {
                return false;
            }

            if (!property.GetMethod.IsStatic && target == null)
            {
                return false;
            }

            try
            {
                value = property.GetValue(target);
                return true;
            }
            catch
            {
                value = null;
                return false;
            }
        }

        return false;
    }

    private static object? ConvertToType(object value, Type targetType)
    {
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (underlyingType.IsInstanceOfType(value))
        {
            return value;
        }

        if (underlyingType.IsEnum)
        {
            return Enum.ToObject(underlyingType, value);
        }

        if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(underlyingType))
        {
            return Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture);
        }

        throw new InvalidCastException();
    }
}
