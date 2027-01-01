using System;
using System.Web.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// Registers <see cref="AbpMvcVirtualPathProvider"/> with ASP.NET's hosting environment
/// when the application is hosted in IIS/System.Web.
/// </summary>
internal static class AbpMvcVirtualFileSystemRegistrar
{
    private static readonly object SyncRoot = new object();

    public static void Register(IServiceProvider serviceProvider)
    {
        if (!HostingEnvironment.IsHosted)
        {
            return;
        }

        lock (SyncRoot)
        {
            var previousProvider = HostingEnvironment.VirtualPathProvider;
            if (previousProvider is AbpMvcVirtualPathProvider)
            {
                return;
            }

            var options = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<AbpMvcVirtualFileSystemOptions>>()
                .Value;
            if (!options.EnableVirtualViews)
            {
                return;
            }

            var virtualFileProvider = serviceProvider.GetRequiredService<IVirtualFileProvider>();
            var provider = new AbpMvcVirtualPathProvider(
                previousProvider,
                virtualFileProvider,
                options
            );

            HostingEnvironment.RegisterVirtualPathProvider(provider);
        }
    }
}
