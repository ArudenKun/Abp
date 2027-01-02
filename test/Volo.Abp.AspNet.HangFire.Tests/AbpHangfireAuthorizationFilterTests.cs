using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Hangfire;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireAuthorizationFilterTests
{
    [Fact]
    public async Task Should_Reject_Unauthenticated_User()
    {
        var authorizationService = new RecordingAuthorizationService();
        var services = BuildServices(null, authorizationService);
        var context = CreateContext(new ClaimsPrincipal(new ClaimsIdentity()), services);

        var filter = new AbpHangfireAuthorizationFilter();
        var result = await filter.AuthorizeAsync(context);

        Assert.False(result);
        Assert.Equal(0, authorizationService.CallCount);
    }

    [Fact]
    public async Task Should_Reject_Tenant_Request_By_Default()
    {
        var authorizationService = new RecordingAuthorizationService();
        var services = BuildServices(Guid.NewGuid(), authorizationService);
        var context = CreateContext(CreatePrincipal("admin"), services);

        var filter = new AbpHangfireAuthorizationFilter();
        var result = await filter.AuthorizeAsync(context);

        Assert.False(result);
        Assert.Equal(0, authorizationService.CallCount);
    }

    [Fact]
    public async Task Should_Allow_Tenant_Request_When_Enabled()
    {
        var authorizationService = new RecordingAuthorizationService();
        var services = BuildServices(Guid.NewGuid(), authorizationService);
        var context = CreateContext(CreatePrincipal("admin"), services);

        var filter = new AbpHangfireAuthorizationFilter(enableTenant: true);
        var result = await filter.AuthorizeAsync(context);

        Assert.True(result);
        Assert.Equal(1, authorizationService.CallCount);
    }

    [Fact]
    public async Task Should_Build_Policy_With_Authentication_Permission_And_Roles()
    {
        var authorizationService = new RecordingAuthorizationService();
        var services = BuildServices(null, authorizationService);
        var user = CreatePrincipal("admin");
        var context = CreateContext(user, services);

        var filter = new AbpHangfireAuthorizationFilter(
            enableTenant: false,
            requiredPermissionName: "Test.Permission",
            requiredRoleNames: new[] { "admin", "" }
        );
        var result = await filter.AuthorizeAsync(context);

        Assert.True(result);
        Assert.Equal(1, authorizationService.CallCount);
        Assert.Same(user, authorizationService.LastUser);
        var requirements = authorizationService.LastRequirements!.ToList();
        Assert.Contains(
            requirements,
            requirement =>
                requirement is PermissionRequirement permission &&
                permission.PermissionName == "Test.Permission"
        );
        var roles = Assert.Single(requirements.OfType<RolesAuthorizationRequirement>());
        Assert.Equal(new[] { "admin" }, roles.AllowedRoles);
    }

    [Fact]
    public async Task Should_Return_False_When_Authorization_Fails()
    {
        var authorizationService = new RecordingAuthorizationService { Succeeded = false };
        var services = BuildServices(null, authorizationService);
        var context = CreateContext(CreatePrincipal("user"), services);

        var filter = new AbpHangfireAuthorizationFilter(requiredRoleNames: new[] { "admin" });
        var result = await filter.AuthorizeAsync(context);

        Assert.False(result);
        Assert.Equal(1, authorizationService.CallCount);
    }

    private static ClaimsPrincipal CreatePrincipal(params string[] roles)
    {
        var claims = new List<Claim> { new Claim(ClaimTypes.Name, "test-user") };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private static IServiceProvider BuildServices(
        Guid? tenantId,
        IAuthorizationService authorizationService
    )
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(new TestCurrentTenant(tenantId));
        services.AddSingleton(authorizationService);
        return services.BuildServiceProvider();
    }

    private static OwinDashboardContext CreateContext(
        ClaimsPrincipal user,
        IServiceProvider services
    )
    {
        var environment = new Dictionary<string, object>
        {
            ["owin.RequestMethod"] = "GET",
            ["owin.RequestScheme"] = "http",
            ["owin.RequestPath"] = "/hangfire",
            ["owin.RequestPathBase"] = string.Empty,
            ["owin.RequestQueryString"] = string.Empty,
            ["owin.RequestHeaders"] = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase),
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase),
            [AbpAspNetConsts.RequestServicesKey] = services,
        };
        var owinContext = new OwinContext(environment);
        owinContext.Request.User = user;
        return new OwinDashboardContext(
            new StubJobStorage(),
            new DashboardOptions(),
            owinContext.Environment
        );
    }

    private sealed class StubJobStorage : JobStorage
    {
        public override IStorageConnection GetConnection()
        {
            throw new NotSupportedException();
        }

        public override IMonitoringApi GetMonitoringApi()
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RecordingAuthorizationService : IAuthorizationService
    {
        public bool Succeeded { get; set; } = true;

        public int CallCount { get; private set; }

        public ClaimsPrincipal? LastUser { get; private set; }

        public IEnumerable<IAuthorizationRequirement>? LastRequirements { get; private set; }

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements
        )
        {
            CallCount++;
            LastUser = user;
            LastRequirements = requirements;
            return Task.FromResult(
                Succeeded ? AuthorizationResult.Success() : AuthorizationResult.Failed()
            );
        }

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            string policyName
        )
        {
            CallCount++;
            LastUser = user;
            return Task.FromResult(
                Succeeded ? AuthorizationResult.Success() : AuthorizationResult.Failed()
            );
        }
    }

    private sealed class TestCurrentTenant : ICurrentTenant
    {
        public TestCurrentTenant(Guid? id)
        {
            Id = id;
        }

        public bool IsAvailable => Id.HasValue;

        public Guid? Id { get; }

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null)
        {
            throw new NotSupportedException();
        }
    }
}
