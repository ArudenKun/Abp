using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Establishes the ambient OWIN context and a per-request DI scope for each OWIN request.
/// </summary>
public class AbpOwinRequestScopeMiddleware
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOwinContextAccessor _owinContextAccessor;

    public AbpOwinRequestScopeMiddleware(
        IServiceProvider serviceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        _serviceProvider = serviceProvider;
        _owinContextAccessor = owinContextAccessor;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        var previousServices = context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);

        using (_owinContextAccessor.Change(context))
        using (var scope = _serviceProvider.CreateScope())
        {
            context.Set(AbpAspNetConsts.RequestServicesKey, scope.ServiceProvider);

            try
            {
                await next();
            }
            finally
            {
                if (previousServices == null)
                {
                    context.Environment.Remove(AbpAspNetConsts.RequestServicesKey);
                }
                else
                {
                    context.Set(AbpAspNetConsts.RequestServicesKey, previousServices);
                }
            }
        }
    }
}
