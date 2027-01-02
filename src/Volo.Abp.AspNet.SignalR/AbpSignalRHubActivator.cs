using System;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.DependencyInjection;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// SignalR 2 <see cref="IHubActivator"/> backed by ABP's <see cref="IServiceProvider"/>.
/// Uses the current OWIN request scope when available; for long-lived transports (for example
/// WebSocket hub invocations) resolves from the root provider and returns the concrete hub instance,
/// because SignalR requires the actual hub type for method dispatch.
/// </summary>
public class AbpSignalRHubActivator : IHubActivator
{
    private readonly IServiceProvider _rootServiceProvider;
    private readonly IOwinContextAccessor _owinContextAccessor;

    public AbpSignalRHubActivator(
        IServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor
    )
    {
        _rootServiceProvider = Check.NotNull(rootServiceProvider, nameof(rootServiceProvider));
        _owinContextAccessor = Check.NotNull(owinContextAccessor, nameof(owinContextAccessor));
    }

    public IHub Create(HubDescriptor descriptor)
    {
        Check.NotNull(descriptor, nameof(descriptor));

        var owinServices = _owinContextAccessor.Context?.Get<IServiceProvider>(
            AbpAspNetConsts.RequestServicesKey
        );
        if (owinServices != null)
        {
            try
            {
                return ResolveHub(owinServices, descriptor.HubType);
            }
            catch (ObjectDisposedException)
            {
                // Long-lived transports (for example WebSocket callbacks) can observe a request
                // service provider from a completed request. Fall back to the root provider.
            }
        }

        return ResolveHub(_rootServiceProvider, descriptor.HubType);
    }

    private static IHub ResolveHub(IServiceProvider serviceProvider, Type hubType)
    {
        var hub = (IHub)(
            serviceProvider.GetService(hubType)
            ?? ActivatorUtilities.CreateInstance(serviceProvider, hubType)
        );

        return serviceProvider.InjectAbpProperties(hub);
    }
}
