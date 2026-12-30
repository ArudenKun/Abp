using System;
using System.Net.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Dispatcher;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.WebApi.Controllers;

/// <summary>
/// Resolves Web API 2 controllers from the current ABP request <see cref="IServiceProvider"/>.
/// </summary>
public class AbpWebApiControllerActivator : IHttpControllerActivator
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public AbpWebApiControllerActivator(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public IHttpController Create(
        HttpRequestMessage request,
        HttpControllerDescriptor controllerDescriptor,
        Type controllerType)
    {
        Check.NotNull(request, nameof(request));
        Check.NotNull(controllerType, nameof(controllerType));

        var services = _serviceProviderAccessor.GetServiceProvider(request);
        var controller = (IHttpController)(services.GetService(controllerType)
            ?? ActivatorUtilities.CreateInstance(services, controllerType));

        if (controller is AbpApiController abpApiController &&
            abpApiController.LazyServiceProvider == null)
        {
            abpApiController.LazyServiceProvider = new AbpLazyServiceProvider(services);
        }

        return controller;
    }
}
