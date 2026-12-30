using System;
using System.Net.Http;
using System.Web.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.AspNet.WebApi;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.WebApi.Controllers;

/// <summary>
/// Base <see cref="ApiController"/> for ABP Web API 2 controllers with lazy-resolved ABP services.
/// </summary>
public abstract class AbpApiController : ApiController
{
    public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

    protected IServiceProvider ServiceProvider =>
        Request?.GetDependencyScope()?.GetService(typeof(IServiceProvider)) as IServiceProvider
        ?? Request?.Properties[AbpWebApiServiceProviderAccessor.RequestServicesPropertyKey] as IServiceProvider
        ?? throw new AbpException("ServiceProvider is not available on the current Web API request.");

    protected IUnitOfWorkManager UnitOfWorkManager => LazyGetRequiredService<IUnitOfWorkManager>();

    protected ICurrentUser CurrentUser => LazyGetRequiredService<ICurrentUser>();

    protected ICurrentTenant CurrentTenant => LazyGetRequiredService<ICurrentTenant>();

    protected IGuidGenerator GuidGenerator => LazyGetRequiredService<IGuidGenerator>();

    protected IClock Clock => LazyGetRequiredService<IClock>();

    protected IObjectMapper ObjectMapper => LazyGetRequiredService<IObjectMapper>();

    protected IAbpAuthorizationService AuthorizationService => LazyGetRequiredService<IAbpAuthorizationService>();

    protected IStringLocalizerFactory StringLocalizerFactory => LazyGetRequiredService<IStringLocalizerFactory>();

    protected ILoggerFactory LoggerFactory => LazyGetRequiredService<ILoggerFactory>();

    protected ILogger Logger => LoggerFactory?.CreateLogger(GetType()) ?? NullLogger.Instance;

    protected TService LazyGetRequiredService<TService>()
        where TService : notnull
    {
        if (LazyServiceProvider != null)
        {
            return LazyServiceProvider.LazyGetRequiredService<TService>();
        }

        return ServiceProvider.GetRequiredService<TService>();
    }
}
