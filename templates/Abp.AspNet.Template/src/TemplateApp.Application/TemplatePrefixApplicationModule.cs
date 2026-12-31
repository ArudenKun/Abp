using System;
using Microsoft.Extensions.DependencyInjection;
using TemplateApp.Books;
using Volo.Abp.Application;
using Volo.Abp.AspNet.FluentValidation;
using Volo.Abp.AspNet.Validly;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;

namespace TemplateApp;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(AbpAspNetIdentityApplicationModule),
    typeof(AbpAspNetPermissionManagementApplicationModule),
    typeof(AbpMapperlyModule),
    typeof(AbpFluentValidationModule),
    typeof(AbpValidlyModule),
    typeof(TemplatePrefixDomainModule),
    typeof(TemplatePrefixApplicationContractsModule)
)]
public class TemplatePrefixApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddEntityCache<Book, BookDto, Guid>();
    }
}