using System;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// SignalR 2 <see cref="IHubActivator"/> backed by ABP's <see cref="IServiceProvider"/>.
/// Uses the current OWIN request scope when available, or creates a child scope tied to the hub's lifetime.
/// </summary>
public class AbpSignalRHubActivator : IHubActivator
{
    private readonly IServiceProvider _rootServiceProvider;
    private readonly IOwinContextAccessor _owinContextAccessor;

    public AbpSignalRHubActivator(
        IServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        _rootServiceProvider = Check.NotNull(rootServiceProvider, nameof(rootServiceProvider));
        _owinContextAccessor = Check.NotNull(owinContextAccessor, nameof(owinContextAccessor));
    }

    public IHub Create(HubDescriptor descriptor)
    {
        Check.NotNull(descriptor, nameof(descriptor));

        var owinServices = _owinContextAccessor.Context?.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
        if (owinServices != null)
        {
            return (IHub)(owinServices.GetService(descriptor.HubType)
                ?? ActivatorUtilities.CreateInstance(owinServices, descriptor.HubType));
        }

        var scope = _rootServiceProvider.CreateScope();
        try
        {
            var hub = (IHub)(scope.ServiceProvider.GetService(descriptor.HubType)
                ?? ActivatorUtilities.CreateInstance(scope.ServiceProvider, descriptor.HubType));

            if (hub is Hub concreteHub)
            {
                return new ScopedHubProxy(concreteHub, scope);
            }

            // If custom IHub doesn't inherit Hub, return directly; scope cannot be hooked to Dispose easily.
            return hub;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

    private sealed class ScopedHubProxy : IHub
    {
        private readonly Hub _inner;
        private readonly IServiceScope _scope;

        public ScopedHubProxy(Hub inner, IServiceScope scope)
        {
            _inner = inner;
            _scope = scope;
        }

        public HubCallerContext Context { get => _inner.Context; set => _inner.Context = value; }
        public IHubCallerConnectionContext<dynamic> Clients { get => _inner.Clients; set => _inner.Clients = value; }
        public Microsoft.AspNet.SignalR.IGroupManager Groups { get => _inner.Groups; set => _inner.Groups = value; }

        public System.Threading.Tasks.Task OnConnected() => _inner.OnConnected();
        public System.Threading.Tasks.Task OnReconnected() => _inner.OnReconnected();
        public System.Threading.Tasks.Task OnDisconnected(bool stopCalled) => _inner.OnDisconnected(stopCalled);

        public void Dispose()
        {
            try
            {
                _inner.Dispose();
            }
            finally
            {
                _scope.Dispose();
            }
        }
    }
}
