using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http.Dependencies;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.WebApi.DependencyInjection;

/// <summary>
/// Web API 2 <see cref="IDependencyResolver"/> backed by ABP's <see cref="IServiceProvider"/>.
/// Uses the OWIN per-request scope when active, or creates a child <see cref="IServiceScope"/>.
/// </summary>
public class AbpWebApiDependencyResolver : IDependencyResolver
{
    private readonly IServiceProvider _rootServiceProvider;
    private readonly IOwinContextAccessor _owinContextAccessor;

    public AbpWebApiDependencyResolver(
        IServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        _rootServiceProvider = Check.NotNull(rootServiceProvider, nameof(rootServiceProvider));
        _owinContextAccessor = Check.NotNull(owinContextAccessor, nameof(owinContextAccessor));
    }

    public IDependencyScope BeginScope()
    {
        var owinContext = _owinContextAccessor.Context;
        var owinServices = owinContext?.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
        if (owinServices != null)
        {
            return new AbpWebApiDependencyScope(owinServices, scope: null);
        }

        var scope = _rootServiceProvider.CreateScope();
        return new AbpWebApiDependencyScope(scope.ServiceProvider, scope);
    }

    public object? GetService(Type serviceType)
    {
        return GetActiveServiceProvider().GetService(serviceType);
    }

    public IEnumerable<object> GetServices(Type serviceType)
    {
        return GetActiveServiceProvider().GetServices(serviceType).Where(s => s != null)!;
    }

    public void Dispose()
    {
    }

    private IServiceProvider GetActiveServiceProvider()
    {
        var owinContext = _owinContextAccessor.Context;
        return owinContext?.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey)
               ?? _rootServiceProvider;
    }

    private sealed class AbpWebApiDependencyScope : IDependencyScope
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IServiceScope? _scope;

        public AbpWebApiDependencyScope(IServiceProvider serviceProvider, IServiceScope? scope)
        {
            _serviceProvider = serviceProvider;
            _scope = scope;
        }

        public object? GetService(Type serviceType) => _serviceProvider.GetService(serviceType);

        public IEnumerable<object> GetServices(Type serviceType) =>
            _serviceProvider.GetServices(serviceType).Where(s => s != null)!;

        public void Dispose()
        {
            _scope?.Dispose();
        }
    }
}
