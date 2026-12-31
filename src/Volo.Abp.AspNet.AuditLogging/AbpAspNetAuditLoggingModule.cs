using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Auditing;
using Volo.Abp.Application;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace Volo.Abp.AuditLogging;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpAuditLoggingDomainModule),
    typeof(AbpDddApplicationModule)
)]
public class AbpAspNetAuditLoggingModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IAuditingStore, AbpAuditingStore>());
        context.Services.AddTransient<IPermissionDefinitionProvider, AuditLoggingPermissionDefinitionProvider>();
    }
}
