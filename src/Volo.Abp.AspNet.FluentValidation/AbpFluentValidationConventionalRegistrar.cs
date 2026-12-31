using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.FluentValidation;

public class AbpFluentValidationConventionalRegistrar : DefaultConventionalRegistrar
{
    protected override bool IsConventionalRegistrationDisabled(Type type)
    {
        if (type.GetInterfaces().Any(x =>
            x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IValidator<>)))
        {
            return base.IsConventionalRegistrationDisabled(type);
        }

        return true;
    }

    protected override ServiceLifetime? GetDefaultLifeTimeOrNull(Type type)
    {
        return ServiceLifetime.Transient;
    }

    protected override List<Type> GetExposedServiceTypes(Type type)
    {
        var serviceTypes = new List<Type> { type };

        var validatedType = GetFirstGenericArgumentOrNull(type, 1);
        if (validatedType != null)
        {
            serviceTypes.Add(typeof(IValidator<>).MakeGenericType(validatedType));
        }

        return serviceTypes;
    }

    private static Type? GetFirstGenericArgumentOrNull(Type? type, int depth)
    {
        if (type == null || depth >= 8)
        {
            return null;
        }

        if (type.IsGenericType && type.GetGenericArguments().Length >= 1)
        {
            return type.GetGenericArguments()[0];
        }

        return GetFirstGenericArgumentOrNull(type.BaseType, depth + 1);
    }
}
