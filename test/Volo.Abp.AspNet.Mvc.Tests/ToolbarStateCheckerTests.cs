using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.SimpleStateChecking;
using Volo.Abp.Users;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ToolbarStateCheckerTests
{
    [Fact]
    public async Task ToolbarManager_Should_Apply_Simple_State_Checkers()
    {
        GlobalFeatureManager.Instance.Enable("Test.ToolbarGlobalFeature");

        try
        {
            var featureChecker = new FakeFeatureChecker("Test.Feature");
            var permissionChecker = new FakePermissionChecker("Allowed.Permission");
            var currentUser = new Mock<ICurrentUser>();
            currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
            using var host = MvcTestOwinHost.Create(configureServices: services =>
            {
                services.Configure<AbpToolbarOptions>(options =>
                {
                    options.Contributors.Add(new StateCheckerContributor());
                });
                services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(featureChecker));
                services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(permissionChecker));
                services.Replace(ServiceDescriptor.Scoped<ICurrentUser>(_ => currentUser.Object));
            });
            using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<IToolbarManager>();

            var toolbar = await manager.GetToolbarAsync(StandardToolbars.Main);

            Assert.Contains(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Feature.cshtml");
            Assert.Contains(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Global.cshtml");
            Assert.Contains(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Authenticated.cshtml");
            Assert.Contains(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Permission.cshtml");
            Assert.Contains(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/CustomAllowed.cshtml");
            Assert.DoesNotContain(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/CustomDenied.cshtml");
        }
        finally
        {
            GlobalFeatureManager.Instance.Disable("Test.ToolbarGlobalFeature");
        }
    }

    [Fact]
    public async Task ToolbarManager_Should_Filter_RequireAuthenticated_For_Anonymous_User()
    {
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpToolbarOptions>(options =>
            {
                options.Contributors.Add(new StateCheckerContributor());
            });
            services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(new FakeFeatureChecker("Test.Feature")));
            services.Replace(
                ServiceDescriptor.Singleton<IPermissionChecker>(new FakePermissionChecker("Allowed.Permission"))
            );
            services.Replace(ServiceDescriptor.Scoped<ICurrentUser>(_ => currentUser.Object));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IToolbarManager>();

        var toolbar = await manager.GetToolbarAsync(StandardToolbars.Main);

        Assert.DoesNotContain(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Authenticated.cshtml");
    }

    [Fact]
    public async Task ToolbarManager_Should_Reject_Disabled_Feature_And_Global_Feature()
    {
        GlobalFeatureManager.Instance.Disable("Test.ToolbarGlobalFeature");

        try
        {
            var featureChecker = new FakeFeatureChecker();
            using var host = MvcTestOwinHost.Create(configureServices: services =>
            {
                services.Configure<AbpToolbarOptions>(options =>
                {
                    options.Contributors.Add(new StateCheckerContributor());
                });
                services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(featureChecker));
                services.Replace(
                    ServiceDescriptor.Singleton<IPermissionChecker>(new FakePermissionChecker("Allowed.Permission"))
                );
            });
            using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<IToolbarManager>();

            var toolbar = await manager.GetToolbarAsync(StandardToolbars.Main);

            Assert.DoesNotContain(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Feature.cshtml");
            Assert.DoesNotContain(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Global.cshtml");
        }
        finally
        {
            GlobalFeatureManager.Instance.Disable("Test.ToolbarGlobalFeature");
        }
    }

    private sealed class StateCheckerContributor : IToolbarContributor
    {
        public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
        {
            if (context.Toolbar.Name != StandardToolbars.Main)
            {
                return Task.CompletedTask;
            }

            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Feature.cshtml")
                    .RequireFeatures("Test.Feature")
            );
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Global.cshtml")
                    .RequireGlobalFeatures("Test.ToolbarGlobalFeature")
            );
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Authenticated.cshtml")
                    .RequireAuthenticated()
            );
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Permission.cshtml")
                    .RequirePermissions("Allowed.Permission")
            );

            var allowed = new ToolbarItem("~/Views/Partial/CustomAllowed.cshtml");
            allowed.StateCheckers.Add(new FixedStateChecker(true));
            context.Toolbar.Items.Add(allowed);

            var denied = new ToolbarItem("~/Views/Partial/CustomDenied.cshtml");
            denied.StateCheckers.Add(new FixedStateChecker(false));
            context.Toolbar.Items.Add(denied);

            return Task.CompletedTask;
        }
    }

    private sealed class FixedStateChecker : ISimpleStateChecker<ToolbarItem>
    {
        private readonly bool _enabled;

        public FixedStateChecker(bool enabled)
        {
            _enabled = enabled;
        }

        public Task<bool> IsEnabledAsync(SimpleStateCheckerContext<ToolbarItem> context)
        {
            return Task.FromResult(_enabled);
        }
    }
}
