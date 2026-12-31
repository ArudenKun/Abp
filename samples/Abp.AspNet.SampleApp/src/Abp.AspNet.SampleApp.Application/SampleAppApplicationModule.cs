using System;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application;
using Volo.Abp.AspNet.FluentValidation;
using Volo.Abp.AspNet.Validly;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(AbpAspNetIdentityApplicationModule),
    typeof(AbpAspNetPermissionManagementApplicationModule),
    typeof(AbpMapperlyModule),
    typeof(AbpFluentValidationModule),
    typeof(AbpValidlyModule),
    typeof(AbpBlobStoringModule),
    typeof(SampleAppDomainModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddEntityCache<Book, BookDto, Guid>();
    }
}
