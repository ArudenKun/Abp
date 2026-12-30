using System;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Mvc.DependencyInjection;

/// <summary>
/// Registers classic ASP.NET MVC controllers as transient services so they can be resolved by
/// <see cref="Controllers.AbpMvcControllerFactory"/>.
/// </summary>
public class AbpMvcConventionalRegistrar : DefaultConventionalRegistrar
{
    protected override bool IsConventionalRegistrationDisabled(Type type)
    {
        return !IsController(type) || base.IsConventionalRegistrationDisabled(type);
    }

    protected virtual bool IsController(Type type)
    {
        return typeof(Controller).IsAssignableFrom(type);
    }

    protected override ServiceLifetime? GetDefaultLifeTimeOrNull(Type type)
    {
        return ServiceLifetime.Transient;
    }
}
