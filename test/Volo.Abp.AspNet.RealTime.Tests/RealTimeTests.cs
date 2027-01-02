using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Volo.Abp;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.AspNet.RealTime.Hubs;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Xunit;

namespace Volo.Abp.AspNet.RealTime.Tests;

public class RealTimeTests
{
    [Fact]
    public async Task OnlineClientManager_Should_Track_Clients_And_Raise_Events()
    {
        var store = new InMemoryOnlineClientStore();
        var manager = new OnlineClientManager(store);
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var clientConnected = 0;
        var clientDisconnected = 0;
        var userConnected = 0;
        var userDisconnected = 0;

        manager.ClientConnected += (_, _) => clientConnected++;
        manager.ClientDisconnected += (_, _) => clientDisconnected++;
        manager.UserConnected += (_, _) => userConnected++;
        manager.UserDisconnected += (_, _) => userDisconnected++;

        await manager.AddAsync(new OnlineClient("conn-1", "127.0.0.1", tenantId, userId));
        await manager.AddAsync(new OnlineClient("conn-2", "127.0.0.1", tenantId, userId));

        Assert.Equal(2, clientConnected);
        Assert.Equal(1, userConnected);
        Assert.Equal(2, (await manager.GetAllClientsAsync()).Count);
        Assert.Equal(2, (await manager.GetAllByUserIdAsync(new UserIdentifier(tenantId, userId))).Count);
        Assert.True(await manager.IsOnlineAsync(new UserIdentifier(tenantId, userId)));
        Assert.NotNull(await manager.GetByConnectionIdOrNullAsync("conn-1"));

        Assert.True(await manager.RemoveAsync("conn-1"));
        Assert.Equal(1, clientDisconnected);
        Assert.Equal(0, userDisconnected);
        Assert.True(await manager.IsOnlineAsync(new UserIdentifier(tenantId, userId)));

        Assert.True(await manager.RemoveAsync("conn-2"));
        Assert.Equal(2, clientDisconnected);
        Assert.Equal(1, userDisconnected);
        Assert.False(await manager.IsOnlineAsync(new UserIdentifier(tenantId, userId)));
        Assert.False(await manager.RemoveAsync("conn-2"));
    }

    [Fact]
    public async Task OnlineClientManager_Should_Filter_By_Tenant_And_Exclude_Anonymous_Clients_For_User_Queries()
    {
        var manager = new OnlineClientManager(new InMemoryOnlineClientStore());
        var userId = Guid.NewGuid();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        await manager.AddAsync(new OnlineClient("host-conn", "ip", null, userId));
        await manager.AddAsync(new OnlineClient("tenant1-conn", "ip", tenant1, userId));
        await manager.AddAsync(new OnlineClient("tenant2-conn", "ip", tenant2, userId));
        await manager.AddAsync(new OnlineClient("anon-conn", "ip", null, null));

        Assert.Single(await manager.GetAllByUserIdAsync(new UserIdentifier(null, userId)));
        Assert.Single(await manager.GetAllByUserIdAsync(new UserIdentifier(tenant1, userId)));
        Assert.Equal(4, (await manager.GetAllClientsAsync()).Count);
        Assert.Empty(await manager.GetAllByUserIdAsync(new UserIdentifier(null, null)));
    }

    [Fact]
    public async Task AbpCommonHub_Should_Add_And_Remove_Online_Client_On_Connect_And_Disconnect()
    {
        var manager = new OnlineClientManager(new InMemoryOnlineClientStore());
        var userId = Guid.NewGuid();
        var infoProvider = new Mock<IOnlineClientInfoProvider>();
        infoProvider
            .Setup(provider => provider.CreateClientForCurrentConnection(It.IsAny<HubCallerContext>()))
            .Returns(() => new OnlineClient("conn-1", "127.0.0.1", null, userId));

        var hub = new AbpCommonHub(manager, infoProvider.Object, NullLogger<AbpCommonHub>.Instance)
        {
            Context = new HubCallerContext(new Mock<IRequest>().Object, "conn-1")
        };

        await hub.OnConnected();
        Assert.Single(await manager.GetAllClientsAsync());
        Assert.True(await manager.IsOnlineAsync(new UserIdentifier(null, userId)));

        await hub.OnReconnected();
        Assert.Single(await manager.GetAllClientsAsync());

        await hub.OnDisconnected(true);
        Assert.Empty(await manager.GetAllClientsAsync());
    }

    [Fact]
    public void AbpCommonHub_Should_Be_Resolvable_From_Di()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetRealTimeTestModule>();
        app.Initialize();

        var hub = app.ServiceProvider.GetService(typeof(AbpCommonHub));
        Assert.NotNull(hub);
    }

    [Fact]
    public void AbpHubBase_Should_Receive_LazyServiceProvider_And_ServiceProvider_From_SignalR_Activator()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetRealTimeTestModule>();
        app.Initialize();

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        var hub = Assert.IsAssignableFrom<AbpCommonHub>(activator.Create(new HubDescriptor
        {
            HubType = typeof(AbpCommonHub),
            Name = "AbpCommon"
        }));

        Assert.NotNull(hub.LazyServiceProvider);
        Assert.NotNull(hub.ServiceProvider);
        Assert.NotNull(hub.LazyServiceProvider.LazyGetRequiredService<IOnlineClientManager>());
    }

    [Fact]
    public void Fallback_AbpHub_Should_Receive_LazyServiceProvider_And_ServiceProvider()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetRealTimeTestModule>();
        app.Initialize();

        var activator = app.ServiceProvider.GetRequiredService<AbpSignalRHubActivator>();
        var hub = Assert.IsAssignableFrom<FallbackAbpHub>(activator.Create(new HubDescriptor
        {
            HubType = typeof(FallbackAbpHub),
            Name = "FallbackAbp"
        }));

        Assert.NotNull(hub.LazyServiceProvider);
        Assert.NotNull(hub.ServiceProvider);
        Assert.NotNull(hub.LazyServiceProvider.LazyGetRequiredService<IOnlineClientManager>());
    }
}

[DisableConventionalRegistration]
public class FallbackAbpHub : AbpHubBase
{
}

[Volo.Abp.Modularity.DependsOn(typeof(AbpAspNetRealTimeModule))]
public class AbpAspNetRealTimeTestModule : Volo.Abp.Modularity.AbpModule
{
}
