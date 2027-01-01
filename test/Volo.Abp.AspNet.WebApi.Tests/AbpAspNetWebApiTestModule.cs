using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.FluentValidation;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.WebApi.Tests;

[DependsOn(typeof(AbpAspNetWebApiModule), typeof(AbpFluentValidationModule))]
public class AbpAspNetWebApiTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker, TestPermissionChecker>());

        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(AbpAspNetWebApiTestModule).Assembly);
        });
    }
}
