using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// SignalR 2 <see cref="HubPipelineModule"/> that establishes an ABP per-invocation DI scope,
/// bridges <see cref="IOwinContextAccessor"/>, <see cref="ICurrentPrincipalAccessor"/>,
/// <see cref="ICurrentTenant"/>, and wraps hub invocations in a <see cref="IUnitOfWork"/>.
/// </summary>
public class AbpSignalRHubPipelineModule : HubPipelineModule
{
    private readonly IServiceProvider _rootServiceProvider;
    private readonly IOwinContextAccessor _owinContextAccessor;

    public AbpSignalRHubPipelineModule(
        IServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        _rootServiceProvider = Check.NotNull(rootServiceProvider, nameof(rootServiceProvider));
        _owinContextAccessor = Check.NotNull(owinContextAccessor, nameof(owinContextAccessor));
    }

    public override Func<IHubIncomingInvokerContext, Task<object>> BuildIncoming(
        Func<IHubIncomingInvokerContext, Task<object>> invoke)
    {
        var inner = base.BuildIncoming(invoke);

        return async context =>
        {
            var environment = context.Hub?.Context?.Request?.Environment;
            var owinContext = environment != null
                ? new OwinContext(environment)
                : _owinContextAccessor.Context;

            using var owinScope = _owinContextAccessor.Change(owinContext);

            // Reuse the OWIN request scope when the request pipeline already created one.
            // This keeps hub dependencies and invocation services in the same DI scope.
            // A disposed scope can be left in the environment after a previous invocation or
            // long-lived transport callback; probe it and create a fresh scope if needed.
            var previousServices = owinContext?.Get<IServiceProvider>(
                AbpAspNetConsts.RequestServicesKey
            );
            var services = previousServices;
            if (services != null)
            {
                try
                {
                    services.GetService<ICurrentPrincipalAccessor>();
                }
                catch (ObjectDisposedException)
                {
                    services = null;
                    previousServices = null;
                }
            }

            IServiceScope? serviceScope = null;
            var requestServicesChanged = false;
            if (services == null)
            {
                serviceScope = _rootServiceProvider.CreateScope();
                services = serviceScope.ServiceProvider;
                if (owinContext != null)
                {
                    owinContext.Set(AbpAspNetConsts.RequestServicesKey, services);
                    requestServicesChanged = true;
                }
            }

            try
            {
                using var serviceScopeDisposable = serviceScope;

                var principal = context.Hub?.Context?.User as ClaimsPrincipal;
                var principalAccessor = services.GetService<ICurrentPrincipalAccessor>();
                using var principalScope = principal != null && principalAccessor != null
                    ? principalAccessor.Change(principal)
                    : null;

                var tenantResolver = services.GetService<ITenantResolver>();
                var currentTenant = services.GetService<ICurrentTenant>();
                IDisposable? tenantScope = null;
                if (tenantResolver != null && currentTenant != null)
                {
                    var resolveResult = await tenantResolver.ResolveTenantIdOrNameAsync();
                    Guid? tenantId = Guid.TryParse(resolveResult.TenantIdOrName, out var parsed)
                        ? parsed
                        : null;
                    tenantScope = currentTenant.Change(tenantId, resolveResult.TenantIdOrName);
                }

                try
                {
                    var signalROptions = services.GetRequiredService<IOptions<AbpAspNetSignalROptions>>().Value;
                    if (!signalROptions.EnableUnitOfWork)
                    {
                        return await inner(context);
                    }

                    var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                    var defaultUowOptions = services.GetRequiredService<IOptions<AbpUnitOfWorkDefaultOptions>>().Value;
                    var uowOptions = new AbpUnitOfWorkOptions
                    {
                        IsTransactional = defaultUowOptions.CalculateIsTransactional(autoValue: true)
                    };

                    using var uow = uowManager.Begin(uowOptions);
                    try
                    {
                        var result = await inner(context);
                        await uow.CompleteAsync(CancellationToken.None);
                        return result;
                    }
                    catch
                    {
                        await uow.RollbackAsync(CancellationToken.None);
                        throw;
                    }
                }
                finally
                {
                    tenantScope?.Dispose();
                }
            }
            finally
            {
                if (requestServicesChanged && owinContext != null)
                {
                    if (previousServices == null)
                    {
                        owinContext.Environment.Remove(AbpAspNetConsts.RequestServicesKey);
                    }
                    else
                    {
                        owinContext.Set(AbpAspNetConsts.RequestServicesKey, previousServices);
                    }
                }
            }
        };
    }
}
