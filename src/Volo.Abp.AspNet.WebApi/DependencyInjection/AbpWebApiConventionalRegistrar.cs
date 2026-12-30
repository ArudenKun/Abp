using System;
using System.Web.Http.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.WebApi.DependencyInjection;

/// <summary>
/// Registers Web API 2 <see cref="IHttpController"/> types as transient services in DI.
/// </summary>
public class AbpWebApiConventionalRegistrar : DefaultConventionalRegistrar
{
    protected override bool IsConventionalRegistrationDisabled(Type type)
    {
        return !typeof(IHttpController).IsAssignableFrom(type) || base.IsConventionalRegistrationDisabled(type);
    }

    protected override ServiceLifetime? GetDefaultLifeTimeOrNull(Type type)
    {
        return ServiceLifetime.Transient;
    }
}
