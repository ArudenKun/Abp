using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.FluentValidation;
using Volo.Abp.AspNet.Imaging;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.WebApi.Tests;

[DependsOn(typeof(AbpAspNetWebApiModule), typeof(AbpFluentValidationModule), typeof(AbpAspNetImagingModule))]
public class AbpAspNetWebApiTestModule : AbpModule
{
    internal static Action<ServiceConfigurationContext>? ConfigureServicesAction { get; set; }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker, TestPermissionChecker>());

        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(AbpAspNetWebApiTestModule).Assembly);
        });

        ConfigureServicesAction?.Invoke(context);
    }
}
