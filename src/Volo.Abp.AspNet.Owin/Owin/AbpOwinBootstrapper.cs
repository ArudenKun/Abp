using System;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Creates, initializes and disposes the ABP application used by an OWIN host.
/// <para>
/// Use <see cref="AbpWebApplication{TStartupModule}"/> together with <c>app.UseAbp()</c>,
/// or call <c>app.UseAbp&lt;TStartupModule&gt;()</c> directly in the OWIN startup class.
/// </para>
/// </summary>
public class AbpOwinBootstrapper : IDisposable
{
    /// <summary>
    /// The <see cref="IAppBuilder.Properties"/> key under which the bootstrapper is stored.
    /// Kept identical to the legacy Abp.Owin key for migration compatibility.
    /// </summary>
    public const string AppBuilderPropertyKey = "_AbpBootstrapper.Instance";

    private static readonly object SyncRoot = new object();
    private static AbpOwinBootstrapper? _current;

    private bool _initialized;
    private bool _shutdown;

    /// <summary>
    /// The most recently initialized bootstrapper in the current application domain.
    /// This allows <c>app.UseAbp()</c> to find the application initialized by
    /// <see cref="AbpWebApplication{TStartupModule}"/>.
    /// </summary>
    public static AbpOwinBootstrapper? Current
    {
        get
        {
            lock (SyncRoot)
            {
                return _current;
            }
        }
    }

    /// <summary>
    /// Creates a bootstrapper for the given startup module.
    /// </summary>
    public static AbpOwinBootstrapper Create<TStartupModule>(
        Action<AbpApplicationCreationOptions>? configureAction = null)
        where TStartupModule : IAbpModule
    {
        return new AbpOwinBootstrapper(typeof(TStartupModule), configureAction);
    }

    /// <summary>
    /// Creates a bootstrapper for the given startup module type.
    /// </summary>
    public static AbpOwinBootstrapper Create(
        Type startupModuleType,
        Action<AbpApplicationCreationOptions>? configureAction = null)
    {
        return new AbpOwinBootstrapper(startupModuleType, configureAction);
    }

    public Type StartupModuleType { get; }

    public IAbpApplicationWithInternalServiceProvider Application { get; }

    public bool IsInitialized => _initialized && !_shutdown && !IsDisposed;

    public bool IsDisposed { get; private set; }

    /// <summary>
    /// The root service provider of the ABP application. Available after <see cref="Initialize"/>.
    /// </summary>
    public IServiceProvider ServiceProvider => Application.ServiceProvider;

    public AbpOwinBootstrapper(
        Type startupModuleType,
        Action<AbpApplicationCreationOptions>? configureAction = null)
    {
        StartupModuleType = Check.NotNull(startupModuleType, nameof(startupModuleType));

        Application = AbpApplicationFactory.Create(
            startupModuleType,
            options =>
            {
                if (string.IsNullOrWhiteSpace(options.Environment))
                {
                    options.Environment = AbpAspNetHostEnvironment.GetEnvironmentName();
                }

                configureAction?.Invoke(options);
            }
        );
    }

    /// <summary>
    /// Initializes the ABP application. Calling it more than once has no effect.
    /// </summary>
    public virtual void Initialize()
    {
        lock (SyncRoot)
        {
            ThrowIfDisposed();

            if (_shutdown)
            {
                throw new AbpException("This bootstrapper has already been shut down and cannot be initialized again.");
            }

            if (_initialized)
            {
                return;
            }

            Application.Initialize();
            _initialized = true;
            _current = this;
        }
    }

    /// <summary>
    /// Gracefully shuts down the ABP application.
    /// </summary>
    public virtual void Shutdown()
    {
        lock (SyncRoot)
        {
            if (!_initialized || _shutdown || IsDisposed)
            {
                return;
            }

            _shutdown = true;

            if (ReferenceEquals(_current, this))
            {
                _current = null;
            }

            Application.Shutdown();
        }
    }

    public virtual void Dispose()
    {
        lock (SyncRoot)
        {
            if (IsDisposed)
            {
                return;
            }

            try
            {
                if (_initialized && !_shutdown)
                {
                    _shutdown = true;

                    if (ReferenceEquals(_current, this))
                    {
                        _current = null;
                    }

                    Application.Shutdown();
                }
            }
            finally
            {
                IsDisposed = true;
                Application.Dispose();

                if (ReferenceEquals(_current, this))
                {
                    _current = null;
                }
            }
        }
    }

    protected virtual void ThrowIfDisposed()
    {
        if (IsDisposed)
        {
            throw new ObjectDisposedException(nameof(AbpOwinBootstrapper));
        }
    }
}
