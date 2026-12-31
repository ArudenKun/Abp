using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Data;

namespace Volo.Abp.AspNet.WebApi.Validation;

/// <summary>
/// Normalizes JSON values bound into <see cref="IHasExtraProperties.ExtraProperties"/>
/// and converts them to configured extension-property types before validation.
/// </summary>
public class AbpApiExtraPropertiesFilter : IActionFilter
{
    public bool AllowMultiple => false;

    public Task<HttpResponseMessage> ExecuteActionFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));

        foreach (var argument in actionContext.ActionArguments.Values)
        {
            NormalizeObject(argument, actionContext, 0);
        }

        return continuation();
    }

    protected virtual void NormalizeObject(object? value, HttpActionContext actionContext, int depth)
    {
        if (value == null || depth > 8)
        {
            return;
        }

        if (value is IHasExtraProperties extensible)
        {
            AbpExtraPropertiesHelper.NormalizeAndConvert(
                extensible,
                extensible.GetType(),
                (key, message) => actionContext.ModelState.AddModelError(key, message)
            );
        }

        if (value is string || value.GetType().IsPrimitive || value is JToken)
        {
            return;
        }

        if (value is IEnumerable enumerable)
        {
            foreach (var item in enumerable)
            {
                NormalizeObject(item, actionContext, depth + 1);
            }

            return;
        }

        foreach (var property in value.GetType().GetProperties())
        {
            if (property.PropertyType == typeof(string) ||
                !property.CanRead ||
                property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var propertyValue = property.GetValue(value);
            if (propertyValue != null &&
                (propertyValue is IHasExtraProperties ||
                 propertyValue is IEnumerable ||
                 property.PropertyType.Assembly == value.GetType().Assembly))
            {
                NormalizeObject(propertyValue, actionContext, depth + 1);
            }
        }
    }
}
