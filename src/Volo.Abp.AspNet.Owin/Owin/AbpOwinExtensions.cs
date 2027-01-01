using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Owin.Middleware;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// OWIN application builder extensions for ABP.
/// </summary>
public static class AbpOwinExtensions
{
    private const string PipelineConfiguredPropertyKey = "_AbpOwinPipelineConfigured";

    /// <summary>
    /// Registers the ABP OWIN request pipeline using the ABP application that was already initialized
    /// (for example by <see cref="AbpWebApplication{TStartupModule}"/>).
    /// </summary>
    public static IAppBuilder UseAbp(
        this IAppBuilder app,
        Action<AbpAspNetOwinOptions>? optionsAction = null
    )
    {
        Check.NotNull(app, nameof(app));

        var bootstrapper = GetBootstrapper(app);
        if (!bootstrapper.IsInitialized)
        {
            throw new AbpInitializationException(
                "The ABP application has not been initialized. "
                    + "Initialize it in Application_Start or use UseAbp<TStartupModule>() in your OWIN startup class."
            );
        }

        if (app.Properties.ContainsKey(PipelineConfiguredPropertyKey))
        {
            return app;
        }

        AbpThreadCultureSanitizer.Sanitize();

        if (bootstrapper.Application.Modules.All(m => m.Type != typeof(AbpAspNetOwinModule)))
        {
            throw new AbpInitializationException(
                $"The startup module '{bootstrapper.StartupModuleType.FullName}' must depend on "
                    + $"'{typeof(AbpAspNetOwinModule).FullName}' to use the ABP OWIN pipeline."
            );
        }

        var options = bootstrapper
            .ServiceProvider.GetRequiredService<IOptions<AbpAspNetOwinOptions>>()
            .Value;

        optionsAction?.Invoke(options);

        var rootServices = bootstrapper.ServiceProvider;
        var requestScopeMiddleware =
            rootServices.GetRequiredService<AbpOwinRequestScopeMiddleware>();

        // Ambient OWIN context + per-request DI scope must be established first.
        app.Use((context, next) => requestScopeMiddleware.InvokeAsync(context, next));

        var correlationIdMiddleware =
            rootServices.GetRequiredService<AbpOwinCorrelationIdMiddleware>();
        app.Use((context, next) => correlationIdMiddleware.InvokeAsync(context, next));

        var securityMiddleware = rootServices.GetRequiredService<AbpOwinSecurityMiddleware>();
        app.Use((context, next) => securityMiddleware.InvokeAsync(context, next));

        var rateLimitingMiddleware = rootServices.GetRequiredService<AbpOwinRateLimitingMiddleware>();
        app.Use((context, next) => rateLimitingMiddleware.InvokeAsync(context, next));

        // Tenant resolution runs before culture resolution so tenant settings
        // (for example the default language setting) can be resolved per request.
        app.Use(
            (context, next) =>
                context
                    .GetAbpRequestServices()
                    .GetRequiredService<AbpOwinMultiTenancyMiddleware>()
                    .InvokeAsync(context, next)
        );

        app.Use(
            (context, next) =>
                context
                    .GetAbpRequestServices()
                    .GetRequiredService<AbpOwinRequestLocalizationMiddleware>()
                    .InvokeAsync(context, next)
        );

        app.Use(
            (context, next) =>
                context
                    .GetAbpRequestServices()
                    .GetRequiredService<AbpOwinAuditingMiddleware>()
                    .InvokeAsync(context, next)
        );

        app.Use(
            (context, next) =>
                context
                    .GetAbpRequestServices()
                    .GetRequiredService<AbpOwinUnitOfWorkMiddleware>()
                    .InvokeAsync(context, next)
        );

        app.Properties[PipelineConfiguredPropertyKey] = true;

        return app;
    }

    /// <summary>
    /// Creates and initializes the ABP application for the given startup module, then registers
    /// the ABP OWIN request pipeline.
    /// </summary>
    public static IAppBuilder UseAbp<TStartupModule>(
        this IAppBuilder app,
        Action<AbpApplicationCreationOptions>? configureAction = null,
        Action<AbpAspNetOwinOptions>? optionsAction = null
    )
        where TStartupModule : IAbpModule
    {
        Check.NotNull(app, nameof(app));

        var bootstrapper = GetBootstrapperOrNull(app);
        if (bootstrapper == null)
        {
            var current = AbpOwinBootstrapper.Current;
            if (
                current != null
                && current.IsInitialized
                && current.StartupModuleType == typeof(TStartupModule)
            )
            {
                bootstrapper = current;
            }
            else
            {
                bootstrapper = AbpOwinBootstrapper.Create<TStartupModule>(configureAction);
            }

            app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = bootstrapper;
        }

        if (bootstrapper.StartupModuleType != typeof(TStartupModule))
        {
            throw new AbpInitializationException(
                $"The bootstrapper in IAppBuilder.Properties is for startup module "
                    + $"'{bootstrapper.StartupModuleType.FullName}', not '{typeof(TStartupModule).FullName}'."
            );
        }

        if (!bootstrapper.IsInitialized)
        {
            bootstrapper.Initialize();
        }

        return app.UseAbp(optionsAction);
    }

    private static AbpOwinBootstrapper GetBootstrapper(IAppBuilder app)
    {
        var bootstrapper = GetBootstrapperOrNull(app);
        if (bootstrapper != null)
        {
            return bootstrapper;
        }

        var current = AbpOwinBootstrapper.Current;
        if (current == null || !current.IsInitialized)
        {
            throw new AbpInitializationException(
                "ABP has not been initialized for this OWIN application. "
                    + "Use UseAbp<TStartupModule>() or inherit from AbpWebApplication<TStartupModule> in Global.asax."
            );
        }

        app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey] = current;
        return current;
    }

    private static AbpOwinBootstrapper? GetBootstrapperOrNull(IAppBuilder app)
    {
        if (
            !app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value)
            || value == null
        )
        {
            return null;
        }

        if (value is AbpOwinBootstrapper bootstrapper)
        {
            return bootstrapper;
        }

        throw new AbpException(
            $"The IAppBuilder property '{AbpOwinBootstrapper.AppBuilderPropertyKey}' must be an "
                + $"instance of '{typeof(AbpOwinBootstrapper).FullName}'."
        );
    }
}
