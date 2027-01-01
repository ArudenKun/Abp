using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Minify;
using Volo.Abp.Minify.NUglify;
using Volo.Abp.Minify.Scripts;
using Volo.Abp.Minify.Styles;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Bundling;

[DependsOn(
    typeof(AbpMinifyModule)
)]
public class AbpAspNetBundlingModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddSingleton<IAbpWebRootFileProvider, AbpWebRootFileProvider>();
        services.TryAddSingleton<IBundleStore, BundleStore>();
        services.TryAddSingleton<IBundleCache, BundleCache>();
        services.TryAddScoped<IWebRequestResources, WebRequestResources>();
        services.TryAddTransient<IScriptBundler, ScriptBundler>();
        services.TryAddTransient<IStyleBundler, StyleBundler>();
        services.TryAddTransient<AbpBundleManager>();
        services.TryAddTransient<IBundleManager>(provider =>
            provider.GetRequiredService<AbpBundleManager>()
        );
        services.TryAddTransient<IJavascriptMinifier, NUglifyJavascriptMinifier>();
        services.TryAddTransient<ICssMinifier, NUglifyCssMinifier>();
    }
}
