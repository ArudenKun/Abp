using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.UI.Navigation;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class NavigationTests
{
    [Fact]
    public async Task Menu_Contributor_Should_Configure_Nested_Ordered_And_Authorized_Menus()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpNavigationOptions>(options =>
            {
                options.MenuContributors.Add(new TestMenuContributor());
            });
        });

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var menuManager = scope.ServiceProvider.GetRequiredService<IMenuManager>();

        var mainMenu = await menuManager.GetAsync(StandardMenus.Main);

        Assert.Equal(StandardMenus.Main, mainMenu.Name);
        Assert.Equal(
            new[] { "Test.First", "Test.Parent" },
            mainMenu.Items.Select(item => item.Name).ToArray()
        );

        var parent = Assert.Single(mainMenu.Items, item => item.Name == "Test.Parent");
        Assert.Equal("fa fa-book", parent.Icon);
        Assert.Equal("test-parent", parent.ElementId);
        Assert.Equal("custom", parent.CustomData["key"]);
        Assert.Equal(2, parent.Items.Count);
        Assert.Equal("Test.Parent.First", parent.Items[0].Name);
        Assert.Equal("Test.Parent.Second", parent.Items[1].Name);
        Assert.DoesNotContain(mainMenu.Items, item => item.Name == "Test.Secret");

        Assert.NotNull(mainMenu.FindMenuItem("Test.Parent"));
        Assert.NotNull(parent.FindMenuItem("Test.Parent.First"));

        var userMenu = await menuManager.GetAsync(StandardMenus.User);
        Assert.Contains(userMenu.Items, item => item.Name == "Test.User.Profile");
    }

    private sealed class TestMenuContributor : IMenuContributor
    {
        public Task ConfigureMenuAsync(MenuConfigurationContext context)
        {
            if (context.Menu.Name == StandardMenus.Main)
            {
                context.Menu.AddItem(
                    new ApplicationMenuItem(
                        "Test.Parent",
                        "Parent",
                        icon: "fa fa-book",
                        order: 10,
                        elementId: "test-parent"
                    )
                        .WithCustomData("key", "custom")
                        .AddItem(
                            new ApplicationMenuItem(
                                "Test.Parent.Second",
                                "Second",
                                "/second",
                                order: 20
                            )
                        )
                        .AddItem(
                            new ApplicationMenuItem(
                                "Test.Parent.First",
                                "First",
                                "/first",
                                order: 10
                            )
                        )
                );

                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.First", "First", "/first", order: 5)
                );

                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.Secret", "Secret", "/secret", order: 15)
                        .RequirePermissions("Test.Secret.Permission")
                );
            }
            else if (context.Menu.Name == StandardMenus.User)
            {
                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.User.Profile", "Profile", "/profile")
                );
            }

            return Task.CompletedTask;
        }
    }
}
