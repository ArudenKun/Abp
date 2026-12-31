using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace Abp.AspNet.SampleApp;

[DependsOn(typeof(AbpVirtualFileSystemModule))]
public class SampleAppDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SampleAppDomainSharedModule>();
        });
    }
}
