using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using TemplateApp.Books;
using Volo.Abp.Application;
using Volo.Abp.AspNet.FluentValidation;
using Volo.Abp.AspNet.Validly;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectExtending.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Threading;

namespace TemplateApp;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(AbpObjectExtendingModule),
    typeof(AbpAspNetIdentityApplicationModule),
    typeof(AbpAspNetPermissionManagementApplicationModule),
    typeof(AbpCachingModule),
    typeof(AbpMapperlyModule),
    typeof(AbpFluentValidationModule),
    typeof(AbpValidlyModule),
    typeof(TemplatePrefixDomainModule),
    typeof(TemplatePrefixApplicationContractsModule)
)]
public class TemplatePrefixApplicationModule : AbpModule
{
    public const string ModuleName = "TemplatePrefix";
    public const string BookEntityName = "Book";

    private static readonly OneTimeRunner OneTimeRunner = new();

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddDistributedMemoryCache();
        context.Services.AddEntityCache<Book, BookDto, Guid>();

        ObjectExtensionManager.Instance.Modules().ConfigureModule<ModuleExtensionConfiguration>(
            ModuleName,
            module =>
            {
                module.ConfigureEntity(
                    BookEntityName,
                    entity =>
                    {
                        entity.AddOrUpdateProperty<string>(
                            "Isbn",
                            property =>
                            {
                                property.DisplayName = new FixedLocalizableString("ISBN");
                                property.Attributes.Add(new StringLengthAttribute(32));
                                property.UI.OnTable.IsVisible = true;
                            }
                        );
                    }
                );
            }
        );
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        OneTimeRunner.Run(() =>
        {
            ModuleExtensionConfigurationHelper.ApplyEntityConfigurations(
                ModuleName,
                BookEntityName,
                entityType: typeof(Book),
                getApiTypes: new[] { typeof(BookDto) },
                createApiTypes: new[] { typeof(CreateUpdateBookDto) },
                updateApiTypes: new[] { typeof(CreateUpdateBookDto) }
            );
        });
    }
}
