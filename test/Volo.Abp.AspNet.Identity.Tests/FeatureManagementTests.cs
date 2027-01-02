using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Volo.Abp.Validation.StringValues;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class TestFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public const string GroupName = "TestFeatureGroup";
    public const string ToggleFeature = GroupName + ".Toggle";
    public const string ChildFeature = GroupName + ".Toggle.Child";
    public const string SelectionFeature = GroupName + ".Selection";
    public const string HostUnavailableFeature = GroupName + ".HostUnavailable";
    public const string RestrictedProviderFeature = GroupName + ".RestrictedProvider";

    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup(
            GroupName,
            new FixedLocalizableString("Test feature group")
        );

        var toggle = group.AddFeature(
            ToggleFeature,
            defaultValue: "false",
            displayName: new FixedLocalizableString("Toggle feature"),
            description: new FixedLocalizableString("Toggle feature description")
        );
        toggle.CreateChild(
            ChildFeature,
            defaultValue: "12",
            displayName: new FixedLocalizableString("Child feature"),
            description: new FixedLocalizableString("Child feature description"),
            valueType: new FreeTextStringValueType(new NumericValueValidator(0, 100))
        );

        group.AddFeature(
            SelectionFeature,
            defaultValue: "One",
            displayName: new FixedLocalizableString("Selection feature"),
            valueType: new SelectionStringValueType
            {
                ItemSource = new StaticSelectionStringValueItemSource(
                    new LocalizableSelectionStringValueItem
                    {
                        Value = "One",
                        DisplayText = new LocalizableStringInfo(
                            "AbpFeatureManagement",
                            "Features"
                        )
                    },
                    new LocalizableSelectionStringValueItem
                    {
                        Value = "Two",
                        DisplayText = new LocalizableStringInfo(
                            "AbpFeatureManagement",
                            "Menu:FeatureManagement"
                        )
                    }
                )
            }
        );

        group.AddFeature(
            HostUnavailableFeature,
            defaultValue: "false",
            displayName: new FixedLocalizableString("Host unavailable feature"),
            isAvailableToHost: false
        );

        group
            .AddFeature(
                RestrictedProviderFeature,
                defaultValue: "false",
                displayName: new FixedLocalizableString("Restricted provider feature")
            )
            .WithProviders("C");
    }
}

public class FeatureManagementTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<IdentityTestModule>();
        app.Initialize();
        return app;
    }

    private static async Task WithUnitOfWorkAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task> action
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    private static ClaimsPrincipal CreateAdminPrincipal()
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
                    new Claim(AbpClaimTypes.UserName, "admin"),
                    new Claim(AbpClaimTypes.Role, "admin")
                },
                "TestAuth"
            )
        );
    }

    private static async Task GrantPermissionsAsync(
        IServiceProvider services,
        params string[] permissions
    )
    {
        var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
        foreach (var permission in permissions)
        {
            await grantRepository.InsertAsync(
                new PermissionGrant(
                    Guid.NewGuid(),
                    permission,
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                )
            );
        }
    }

    [Fact]
    public async Task Feature_Management_Permissions_Should_Be_Defined()
    {
        using var app = CreateApp();
        var permissionDefinitionManager =
            app.ServiceProvider.GetRequiredService<IPermissionDefinitionManager>();

        var names = (await permissionDefinitionManager.GetPermissionsAsync())
            .Select(permission => permission.Name)
            .ToList();

        Assert.Contains(FeatureManagementPermissions.ManageHostFeatures, names);
    }

    [Fact]
    public async Task FeatureAppService_Should_Get_Update_And_Delete_Host_Features()
    {
        using var app = CreateApp();
        var principalAccessor =
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        await WithUnitOfWorkAsync(
            app,
            services =>
                GrantPermissionsAsync(
                    services,
                    FeatureManagementPermissions.ManageHostFeatures
                )
        );

        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var featureAppService = services.GetRequiredService<IFeatureAppService>();

                var result = await featureAppService.GetAsync(
                    TenantFeatureValueProvider.ProviderName,
                    null
                );
                var group = result.Groups.Single(g =>
                    g.Name == TestFeatureDefinitionProvider.GroupName
                );

                Assert.Equal("Test feature group", group.DisplayName);
                var featureNames = group.Features.Select(feature => feature.Name).ToList();
                Assert.Contains(TestFeatureDefinitionProvider.ToggleFeature, featureNames);
                Assert.Contains(TestFeatureDefinitionProvider.ChildFeature, featureNames);
                Assert.Contains(TestFeatureDefinitionProvider.SelectionFeature, featureNames);
                Assert.DoesNotContain(
                    TestFeatureDefinitionProvider.HostUnavailableFeature,
                    featureNames
                );
                Assert.DoesNotContain(
                    TestFeatureDefinitionProvider.RestrictedProviderFeature,
                    featureNames
                );

                var toggle = group.Features.Single(feature =>
                    feature.Name == TestFeatureDefinitionProvider.ToggleFeature
                );
                Assert.Equal("Toggle feature", toggle.DisplayName);
                Assert.Equal("Toggle feature description", toggle.Description);
                Assert.Equal("false", toggle.Value);
                Assert.Equal(0, toggle.Depth);
                Assert.IsType<ToggleStringValueType>(toggle.ValueType);

                var child = group.Features.Single(feature =>
                    feature.Name == TestFeatureDefinitionProvider.ChildFeature
                );
                Assert.Equal(TestFeatureDefinitionProvider.ToggleFeature, child.ParentName);
                Assert.Equal(1, child.Depth);
                Assert.Equal("12", child.Value);
                Assert.IsType<FreeTextStringValueType>(child.ValueType);

                var selection = group.Features.Single(feature =>
                    feature.Name == TestFeatureDefinitionProvider.SelectionFeature
                );
                Assert.Equal("One", selection.Value);
                var selectionType = Assert.IsType<SelectionStringValueType>(
                    selection.ValueType
                );
                Assert.Equal(2, selectionType.ItemSource.Items.Count);

                await featureAppService.UpdateAsync(
                    TenantFeatureValueProvider.ProviderName,
                    null,
                    new UpdateFeaturesDto
                    {
                        Features = new List<UpdateFeatureDto>
                        {
                            new UpdateFeatureDto
                            {
                                Name = TestFeatureDefinitionProvider.ToggleFeature,
                                Value = "true"
                            },
                            new UpdateFeatureDto
                            {
                                Name = TestFeatureDefinitionProvider.ChildFeature,
                                Value = "42"
                            },
                            new UpdateFeatureDto
                            {
                                Name = TestFeatureDefinitionProvider.SelectionFeature,
                                Value = "Two"
                            }
                        }
                    }
                );

                var featureManager = services.GetRequiredService<IFeatureManager>();
                var toggleValue = await featureManager.GetOrNullWithProviderAsync(
                    TestFeatureDefinitionProvider.ToggleFeature,
                    TenantFeatureValueProvider.ProviderName,
                    null!
                );
                Assert.Equal("true", toggleValue.Value);
                Assert.Equal(
                    TenantFeatureValueProvider.ProviderName,
                    toggleValue.Provider.Name
                );

                var childValue = await featureManager.GetOrNullWithProviderAsync(
                    TestFeatureDefinitionProvider.ChildFeature,
                    TenantFeatureValueProvider.ProviderName,
                    null!
                );
                Assert.Equal("42", childValue.Value);

                var selectionValue = await featureManager.GetOrNullWithProviderAsync(
                    TestFeatureDefinitionProvider.SelectionFeature,
                    TenantFeatureValueProvider.ProviderName,
                    null!
                );
                Assert.Equal("Two", selectionValue.Value);
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var featureAppService = services.GetRequiredService<IFeatureAppService>();
                await featureAppService.DeleteAsync(
                    TenantFeatureValueProvider.ProviderName,
                    null
                );
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var managementStore = services.GetRequiredService<IFeatureManagementStore>();
                Assert.Null(
                    await managementStore.GetOrNullAsync(
                        TestFeatureDefinitionProvider.ToggleFeature,
                        TenantFeatureValueProvider.ProviderName,
                        null!
                    )
                );
                Assert.Null(
                    await managementStore.GetOrNullAsync(
                        TestFeatureDefinitionProvider.ChildFeature,
                        TenantFeatureValueProvider.ProviderName,
                        null!
                    )
                );

                var featureAppService = services.GetRequiredService<IFeatureAppService>();
                var result = await featureAppService.GetAsync(
                    TenantFeatureValueProvider.ProviderName,
                    null
                );
                var group = result.Groups.Single(g =>
                    g.Name == TestFeatureDefinitionProvider.GroupName
                );
                var toggle = group.Features.Single(feature =>
                    feature.Name == TestFeatureDefinitionProvider.ToggleFeature
                );
                Assert.Equal("false", toggle.Value);
            });
        }
    }

    [Fact]
    public async Task FeatureAppService_Should_Enforce_Provider_Policies()
    {
        using var app = CreateApp();
        var principalAccessor =
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var featureAppService = services.GetRequiredService<IFeatureAppService>();
                await Assert.ThrowsAsync<AbpAuthorizationException>(() =>
                    featureAppService.GetAsync(TenantFeatureValueProvider.ProviderName, null)
                );
            });

            await WithUnitOfWorkAsync(
                app,
                services =>
                    GrantPermissionsAsync(
                        services,
                        FeatureManagementPermissions.ManageHostFeatures
                    )
            );

            await WithUnitOfWorkAsync(app, async services =>
            {
                var featureAppService = services.GetRequiredService<IFeatureAppService>();
                var hostResult = await featureAppService.GetAsync(
                    TenantFeatureValueProvider.ProviderName,
                    null
                );
                Assert.NotNull(hostResult);

                await Assert.ThrowsAsync<AbpAuthorizationException>(() =>
                    featureAppService.GetAsync(
                        TenantFeatureValueProvider.ProviderName,
                        Guid.NewGuid().ToString()
                    )
                );
            });

            await WithUnitOfWorkAsync(
                app,
                services =>
                    GrantPermissionsAsync(
                        services,
                        TenantManagementPermissions.Tenants.ManageFeatures
                    )
            );

            await WithUnitOfWorkAsync(app, async services =>
            {
                var featureAppService = services.GetRequiredService<IFeatureAppService>();
                var tenantResult = await featureAppService.GetAsync(
                    TenantFeatureValueProvider.ProviderName,
                    Guid.NewGuid().ToString()
                );
                Assert.NotNull(tenantResult);

                await Assert.ThrowsAsync<AbpException>(() =>
                    featureAppService.GetAsync("UnknownProvider", null)
                );
            });
        }
    }
}
