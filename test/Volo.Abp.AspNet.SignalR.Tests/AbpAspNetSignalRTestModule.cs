using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.SignalR.Tests;

[DependsOn(typeof(AbpAspNetSignalRModule))]
public class AbpAspNetSignalRTestModule : AbpModule
{
}
