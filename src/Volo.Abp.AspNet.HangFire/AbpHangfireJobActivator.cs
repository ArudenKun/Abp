using System;
using Hangfire;
using Hangfire.Server;
using Microsoft.Extensions.DependencyInjection;

namespace Volo.Abp.AspNet.Hangfire;

/// <summary>
/// Creates a new dependency injection scope for every Hangfire job activation and
/// resolves the job instance from that scope.
/// </summary>
public class AbpHangfireJobActivator : JobActivator
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IServiceProvider _serviceProvider;

    public AbpHangfireJobActivator(
        IServiceScopeFactory serviceScopeFactory,
        IServiceProvider serviceProvider
    )
    {
        _serviceScopeFactory = Check.NotNull(serviceScopeFactory, nameof(serviceScopeFactory));
        _serviceProvider = Check.NotNull(serviceProvider, nameof(serviceProvider));
    }

    public override object ActivateJob(Type jobType)
    {
        Check.NotNull(jobType, nameof(jobType));
        return _serviceProvider.GetRequiredService(jobType);
    }

    [Obsolete("Please implement/use the BeginScope(JobActivatorContext) method instead. Will be removed in 2.0.0.")]
    public override JobActivatorScope BeginScope()
    {
        return new ServiceScopeJobActivatorScope(_serviceScopeFactory.CreateScope());
    }

    public override JobActivatorScope BeginScope(JobActivatorContext context)
    {
        return new ServiceScopeJobActivatorScope(_serviceScopeFactory.CreateScope());
    }

    public override JobActivatorScope BeginScope(PerformContext context)
    {
        return new ServiceScopeJobActivatorScope(_serviceScopeFactory.CreateScope());
    }

    private sealed class ServiceScopeJobActivatorScope : JobActivatorScope
    {
        private readonly IServiceScope _scope;

        public ServiceScopeJobActivatorScope(IServiceScope scope)
        {
            _scope = scope;
        }

        public override object Resolve(Type type)
        {
            return _scope.ServiceProvider.GetRequiredService(type);
        }

        public override void DisposeScope()
        {
            _scope.Dispose();
        }
    }
}
