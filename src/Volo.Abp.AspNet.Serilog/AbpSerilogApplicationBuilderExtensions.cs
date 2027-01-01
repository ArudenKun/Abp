using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNetCore.Serilog;

/// <summary>
/// Registers Serilog request log-context enrichers in the OWIN pipeline.
/// Call it after <c>app.UseAbp()</c> so it runs inside the ABP request scope and after
/// tenant resolution.
/// </summary>
public static class AbpSerilogApplicationBuilderExtensions
{
    public static IAppBuilder UseAbpSerilogEnrichers(this IAppBuilder app)
    {
        Check.NotNull(app, nameof(app));

        return app.Use((context, next) =>
            context
                .GetAbpRequestServices()
                .GetRequiredService<AbpSerilogMiddleware>()
                .InvokeAsync(context, next)
        );
    }
}
