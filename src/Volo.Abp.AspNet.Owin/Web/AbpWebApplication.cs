using System;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin.Web;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Base <see cref="HttpApplication"/> class that initializes and disposes the ABP application
/// for an IIS hosted OWIN application. Inherit from this class in Global.asax instead of
/// <see cref="HttpApplication"/> and call <c>app.UseAbp()</c> in the OWIN startup class.
/// </summary>
/// <typeparam name="TStartupModule">The application startup module.</typeparam>
public abstract class AbpWebApplication<TStartupModule> : HttpApplication
    where TStartupModule : IAbpModule
{
    private static readonly object SyncRoot = new object();
    private static AbpOwinBootstrapper? _bootstrapper;
    private static Action<AbpApplicationCreationOptions>? _configureBootstrapperAction;

    /// <summary>
    /// Gets the <see cref="AbpOwinBootstrapper"/> instance used by this web application.
    /// </summary>
    public static AbpOwinBootstrapper Bootstrapper
    {
        get
        {
            if (_bootstrapper == null)
            {
                lock (SyncRoot)
                {
                    if (_bootstrapper == null)
                    {
                        _bootstrapper = AbpOwinBootstrapper.Create<TStartupModule>(_configureBootstrapperAction);
                    }
                }
            }

            return _bootstrapper;
        }
    }

    /// <summary>
    /// Configures the <see cref="AbpApplicationCreationOptions"/> before the bootstrapper is created.
    /// Autofac and <c>Volo.Abp.Autofac</c> are configured by default; use this hook only for
    /// additional creation options (for example registering services or overriding the service provider).
    /// Call this method before the <see cref="Bootstrapper"/> property is accessed for the first time.
    /// </summary>
    public static void ConfigureBootstrapper(Action<AbpApplicationCreationOptions> configureAction)
    {
        Check.NotNull(configureAction, nameof(configureAction));

        lock (SyncRoot)
        {
            if (_bootstrapper != null)
            {
                throw new AbpException(
                    "The AbpWebApplication bootstrapper has already been created. " +
                    $"Call {nameof(ConfigureBootstrapper)} before accessing {nameof(Bootstrapper)}."
                );
            }

            _configureBootstrapperAction = configureAction;
        }
    }

    protected virtual void Application_Start(object sender, EventArgs e)
    {
        AbpThreadCultureSanitizer.Sanitize();
        Bootstrapper.Initialize();
    }

    protected virtual void Application_End(object sender, EventArgs e)
    {
        AbpOwinBootstrapper? bootstrapper;
        lock (SyncRoot)
        {
            bootstrapper = _bootstrapper;
            _bootstrapper = null;
        }

        bootstrapper?.Dispose();
    }

    /// <summary>
    /// Resets the static bootstrapper state. Intended for tests only.
    /// </summary>
    internal static void ResetForTests()
    {
        AbpOwinBootstrapper? bootstrapper;
        lock (SyncRoot)
        {
            bootstrapper = _bootstrapper;
            _bootstrapper = null;
            _configureBootstrapperAction = null;
        }

        bootstrapper?.Dispose();
    }

    protected virtual void Session_Start(object sender, EventArgs e)
    {
    }

    protected virtual void Session_End(object sender, EventArgs e)
    {
    }

    protected virtual void Application_BeginRequest(object sender, EventArgs e)
    {
    }

    protected virtual void Application_AuthenticateRequest(object sender, EventArgs e)
    {
    }

    protected virtual void Application_PostAuthenticateRequest(object sender, EventArgs e)
    {
        SetCurrentCulture();
    }

    protected virtual void Application_EndRequest(object sender, EventArgs e)
    {
    }

    protected virtual void Application_Error(object sender, EventArgs e)
    {
        var httpContext = HttpContext.Current;
        if (httpContext == null)
        {
            return;
        }

        var exception = httpContext.Server.GetLastError();
        if (exception == null)
        {
            return;
        }

        while (exception is HttpUnhandledException && exception.InnerException != null)
        {
            exception = exception.InnerException;
        }

        var bootstrapper = _bootstrapper;
        if (bootstrapper == null || !bootstrapper.IsInitialized)
        {
            return;
        }

        var handler = bootstrapper.ServiceProvider.GetService<IAbpWebErrorHandler>();
        handler?.TryHandle(new HttpContextWrapper(httpContext), exception);
    }

    /// <summary>
    /// Legacy extension hook. Request culture is applied per OWIN request by
    /// <c>AbpOwinRequestLocalizationMiddleware</c>; override if you need additional behavior.
    /// </summary>
    protected virtual void SetCurrentCulture()
    {
    }
}
