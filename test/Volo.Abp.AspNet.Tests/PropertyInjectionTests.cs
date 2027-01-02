using System;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.DependencyInjection;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class PropertyInjectionTests
{
    public sealed class ScopedValue
    {
    }

    public sealed class DiInjectedService : ITransientDependency
    {
        public IAbpLazyServiceProvider LazyServiceProvider { get; set; } = default!;

        public IServiceProvider ServiceProvider { get; set; } = default!;
    }

    public sealed class InjectionTarget
    {
        public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

        public IServiceProvider? ServiceProvider { get; set; }
    }

    [Fact]
    public void Autofac_Conventions_Should_Inject_Properties_For_Di_Resolved_Services()
    {
        using var app = CreateApp();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<DiInjectedService>();
        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedValue>();

        Assert.NotNull(service.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            service.LazyServiceProvider.LazyGetRequiredService<ScopedValue>()
        );
        Assert.NotNull(service.ServiceProvider);
    }

    [Fact]
    public void InjectAbpProperties_Should_Populate_Unset_Properties_Using_The_Given_Scope()
    {
        using var app = CreateApp();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedValue>();
        var target = new InjectionTarget();

        scope.ServiceProvider.InjectAbpProperties(target);

        Assert.NotNull(target.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            target.LazyServiceProvider!.LazyGetRequiredService<ScopedValue>()
        );
        Assert.NotNull(target.ServiceProvider);
        Assert.Same(
            scopedValue,
            target.ServiceProvider!.GetRequiredService<ScopedValue>()
        );
    }

    [Fact]
    public void InjectAbpProperties_Should_Not_Overwrite_Existing_Values()
    {
        using var app = CreateApp();
        app.Initialize();

        using var scope = app.ServiceProvider.CreateScope();
        var existingLazy = scope.ServiceProvider.GetRequiredService<IAbpLazyServiceProvider>();
        var existingProvider = new TestServiceProvider(scope.ServiceProvider, null);
        var target = new InjectionTarget
        {
            LazyServiceProvider = existingLazy,
            ServiceProvider = existingProvider
        };

        scope.ServiceProvider.InjectAbpProperties(target);

        Assert.Same(existingLazy, target.LazyServiceProvider);
        Assert.Same(existingProvider, target.ServiceProvider);
    }

    [Fact]
    public void InjectAbpProperties_Should_Fall_Back_When_InjectPropertiesService_Is_Not_Supported()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedValue>();
        services.AddTransient<IInjectPropertiesService, NullInjectPropertiesService>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedValue>();
        var target = new InjectionTarget();

        scope.ServiceProvider.InjectAbpProperties(target);

        Assert.NotNull(target.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            target.LazyServiceProvider!.LazyGetRequiredService<ScopedValue>()
        );
        Assert.Same(scope.ServiceProvider, target.ServiceProvider);
    }

    [Fact]
    public void InjectAbpProperties_Should_Skip_Autofac_Injector_For_Non_Autofac_Providers()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedValue>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // A service collection can still expose AutoFacInjectPropertiesService when the app uses
        // a non-Autofac IServiceProviderFactory; it must not be called against a foreign provider.
        var injector = new AutoFacInjectPropertiesService(scope.ServiceProvider);
        var providerWrapper = new TestServiceProvider(scope.ServiceProvider, injector);
        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedValue>();
        var target = new InjectionTarget();

        providerWrapper.InjectAbpProperties(target);

        Assert.NotNull(target.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            target.LazyServiceProvider!.LazyGetRequiredService<ScopedValue>()
        );
        Assert.Same(providerWrapper, target.ServiceProvider);
    }

    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        return TestAppHelper.Create(services => services.AddScoped<ScopedValue>());
    }

    private sealed class TestServiceProvider : IServiceProvider
    {
        private readonly IServiceProvider _inner;
        private readonly IInjectPropertiesService? _injectPropertiesService;

        public TestServiceProvider(
            IServiceProvider inner,
            IInjectPropertiesService? injectPropertiesService)
        {
            _inner = inner;
            _injectPropertiesService = injectPropertiesService;
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IInjectPropertiesService) && _injectPropertiesService != null)
            {
                return _injectPropertiesService;
            }

            return _inner.GetService(serviceType);
        }
    }
}
