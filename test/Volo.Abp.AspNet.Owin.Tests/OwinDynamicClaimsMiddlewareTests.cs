using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.Security.Claims;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class UpdatingDynamicClaimsContributor : IAbpDynamicClaimsPrincipalContributor
{
    public Task ContributeAsync(AbpClaimsPrincipalContributorContext context)
    {
        var identity = context.ClaimsPrincipal.Identities.First();
        foreach (var claim in identity.FindAll("dynamic").ToList())
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim("dynamic", "updated"));
        return Task.CompletedTask;
    }
}

public class ClearingDynamicClaimsContributor : IAbpDynamicClaimsPrincipalContributor
{
    public Task ContributeAsync(AbpClaimsPrincipalContributorContext context)
    {
        context.ClaimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        return Task.CompletedTask;
    }
}

public class OwinDynamicClaimsMiddlewareTests
{
    private static Action<IServiceCollection> EnableDynamicClaims<TContributor>()
        where TContributor : class, IAbpDynamicClaimsPrincipalContributor
    {
        return services =>
        {
            services.AddTransient<TContributor>();
            services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
            {
                options.IsDynamicClaimsEnabled = true;
                if (!options.DynamicContributors.Contains(typeof(TContributor)))
                {
                    options.DynamicContributors.Add(typeof(TContributor));
                }
            });
        };
    }

    [Fact]
    public async Task Dynamic_Claims_Middleware_Should_Update_Current_Principal()
    {
        ClaimsPrincipal? captured = null;
        System.Security.Principal.IPrincipal? capturedThreadPrincipal = null;
        System.Security.Principal.IPrincipal? capturedHttpContextPrincipal = null;
        using var host = OwinTestHost.Create(
            configureServices: EnableDynamicClaims<UpdatingDynamicClaimsContributor>(),
            configurePipeline: app =>
            {
                app.UseAbpDynamicClaims();
                app.Run(context =>
                {
                    captured = (ClaimsPrincipal)context.Request.User;
                    capturedThreadPrincipal = Thread.CurrentPrincipal;
                    capturedHttpContextPrincipal = HttpContext.Current?.User;
                    return Task.CompletedTask;
                });
            }
        );

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.Name, "john"),
                    new Claim("dynamic", "old")
                },
                "TestAuth"
            )
        );
        var context = OwinTestHelper.CreateContext(user: principal);

        var previousHttpContext = HttpContext.Current;
        var previousThreadPrincipal = Thread.CurrentPrincipal;
        try
        {
            HttpContext.Current = new HttpContext(
                new HttpRequest("", "http://localhost/", ""),
                new HttpResponse(new StringWriter())
            );

            await host.InvokeAsync(context);

            Assert.NotNull(captured);
            Assert.Equal("updated", captured!.FindFirst("dynamic")?.Value);
            Assert.Equal("TestAuth", captured.Identity?.AuthenticationType);
            Assert.Same(captured, context.Request.User);
            Assert.Same(captured, HttpContext.Current.User);
            Assert.Same(captured, capturedThreadPrincipal);
            Assert.Same(captured, capturedHttpContextPrincipal);
        }
        finally
        {
            HttpContext.Current = previousHttpContext;
            Thread.CurrentPrincipal = previousThreadPrincipal;
        }
    }

    [Fact]
    public async Task Dynamic_Claims_Middleware_Should_Be_Disabled_By_Default()
    {
        ClaimsPrincipal? captured = null;
        using var host = OwinTestHost.Create(configurePipeline: app =>
        {
            app.UseAbpDynamicClaims();
            app.Run(context =>
            {
                captured = (ClaimsPrincipal)context.Request.User;
                return Task.CompletedTask;
            });
        });

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.Name, "john"),
                    new Claim("dynamic", "old")
                },
                "TestAuth"
            )
        );
        var context = OwinTestHelper.CreateContext(user: principal);

        await host.InvokeAsync(context);

        Assert.Same(principal, captured);
        Assert.Equal("old", captured!.FindFirst("dynamic")?.Value);
    }

    [Fact]
    public async Task Dynamic_Claims_Middleware_Should_Clear_Principal_When_Result_Is_Unauthenticated()
    {
        ClaimsPrincipal? captured = null;
        using var host = OwinTestHost.Create(
            configureServices: EnableDynamicClaims<ClearingDynamicClaimsContributor>(),
            configurePipeline: app =>
            {
                app.UseAbpDynamicClaims();
                app.Run(context =>
                {
                    captured = (ClaimsPrincipal)context.Request.User;
                    return Task.CompletedTask;
                });
            }
        );

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "john") }, "TestAuth")
        );
        var context = OwinTestHelper.CreateContext(user: principal);

        await host.InvokeAsync(context);

        Assert.NotNull(captured);
        Assert.False(captured!.Identity?.IsAuthenticated ?? false);
        Assert.False(context.Request.User.Identity?.IsAuthenticated ?? false);
    }
}
