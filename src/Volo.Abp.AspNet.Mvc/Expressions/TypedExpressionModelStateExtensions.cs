using System;
using System.Linq.Expressions;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions;

/// <summary>
/// Strongly typed ModelStateDictionary extensions using model property lambda expressions.
/// </summary>
public static class TypedExpressionModelStateExtensions
{
    public static void AddModelError<TModel>(
        this ModelStateDictionary modelStateDictionary,
        Expression<Func<TModel, object>> keyExpression,
        string errorMessage)
    {
        if (modelStateDictionary == null)
        {
            throw new ArgumentNullException(nameof(modelStateDictionary));
        }

        if (keyExpression == null)
        {
            throw new ArgumentNullException(nameof(keyExpression));
        }

        var key = TypedExpressionModelStateResolver.GetModelStateKey(keyExpression);
        var modelState = GetModelStateForKey(modelStateDictionary, key);
        modelState.Errors.Add(errorMessage);
    }

    public static void AddModelError<TModel>(
        this ModelStateDictionary modelStateDictionary,
        Expression<Func<TModel, object>> keyExpression,
        Exception exception)
    {
        if (modelStateDictionary == null)
        {
            throw new ArgumentNullException(nameof(modelStateDictionary));
        }

        if (keyExpression == null)
        {
            throw new ArgumentNullException(nameof(keyExpression));
        }

        var key = TypedExpressionModelStateResolver.GetModelStateKey(keyExpression);
        var modelState = GetModelStateForKey(modelStateDictionary, key);
        modelState.Errors.Add(exception);
    }

    private static ModelState GetModelStateForKey(ModelStateDictionary modelStateDictionary, string key)
    {
        if (!modelStateDictionary.TryGetValue(key, out var modelState))
        {
            modelState = new ModelState();
            modelStateDictionary[key] = modelState;
        }

        return modelState;
    }
}
