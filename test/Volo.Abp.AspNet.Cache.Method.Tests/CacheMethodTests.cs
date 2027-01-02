using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Cache.Method.Tests;

public class CacheMethodTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp<TModule>()
        where TModule : IAbpModule
    {
        var app = AbpApplicationFactory.Create<TModule>();
        app.Initialize();
        return app;
    }

    private static ClaimsPrincipal CreatePrincipal(Guid userId)
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, userId.ToString()),
                    new Claim(AbpClaimTypes.UserName, "user-" + userId.ToString("N").Substring(0, 6))
                },
                "TestAuth"
            )
        );
    }

    private static ClaimsPrincipal CreateAnonymousPrincipal()
    {
        return new ClaimsPrincipal(new ClaimsIdentity());
    }

    private static async Task<T> InScopeAsync<T>(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task<T>> action,
        Guid? tenantId = null,
        ClaimsPrincipal? principal = null
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var principalAccessor = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        using var tenantScope = tenantId.HasValue ? currentTenant.Change(tenantId) : null;
        using var principalScope = principal != null ? principalAccessor.Change(principal) : null;

        return await action(scope.ServiceProvider);
    }

    private static async Task<T> InUnitOfWorkAsync<T>(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task<T>> action,
        Guid? tenantId = null,
        ClaimsPrincipal? principal = null,
        bool complete = true,
        bool transactional = true
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var principalAccessor = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        using var tenantScope = tenantId.HasValue ? currentTenant.Change(tenantId) : null;
        using var principalScope = principal != null ? principalAccessor.Change(principal) : null;
        using var uow = uowManager.Begin(
            new AbpUnitOfWorkOptions { IsTransactional = transactional }
        );

        var result = await action(scope.ServiceProvider);
        if (complete)
        {
            await uow.CompleteAsync();
        }

        return result;
    }

    private static Task SeedBookAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Guid id,
        string name,
        Guid? tenantId = null
    )
    {
        return InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository = services.GetRequiredService<IRepository<CacheBook, Guid>>();
                await repository.InsertAsync(new CacheBook(id, name, tenantId), autoSave: true);
                return true;
            },
            tenantId
        );
    }

    private static Task SeedSharedItemAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Guid id,
        string name
    )
    {
        return InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository = services.GetRequiredService<IRepository<CacheSharedItem, Guid>>();
                await repository.InsertAsync(new CacheSharedItem(id, name), autoSave: true);
                return true;
            }
        );
    }

    [Fact]
    public async Task Should_Cache_Async_Method_And_Invalidate_On_Entity_Change()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var bookId = Guid.NewGuid();
        await SeedBookAsync(app, bookId, "Initial");

        var first = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("v1")
        );
        var second = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("v1")
        );

        Assert.Equal(first, second);
        Assert.Contains("Initial", first);
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );

        await InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository = services.GetRequiredService<IRepository<CacheBook, Guid>>();
                var book = await repository.GetAsync(bookId);
                book.Name = "Updated";
                await repository.UpdateAsync(book, autoSave: true);
                return true;
            }
        );

        var third = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("v1")
        );
        Assert.Contains("Updated", third);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );
    }

    [Fact]
    public async Task Should_Cache_Sync_Method_And_Null_Results()
    {
        using var app = CreateApp<CacheMethodTestModule>();

        var sync1 = await InScopeAsync(
            app,
            services =>
                Task.FromResult(services.GetRequiredService<ICacheBookService>().GetSync("a"))
        );
        var sync2 = await InScopeAsync(
            app,
            services =>
                Task.FromResult(services.GetRequiredService<ICacheBookService>().GetSync("a"))
        );
        Assert.Equal("sync:a", sync1);
        Assert.Equal(sync1, sync2);
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("sync")
        );

        var null1 = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetNullAsync()
        );
        var null2 = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetNullAsync()
        );
        Assert.Null(null1);
        Assert.Null(null2);
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("null-result")
        );
    }

    [Fact]
    public async Task Should_Isolate_CurrentUser_And_AuthenticatedUser_Scopes()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();

        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user1)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user1)
        );
        var user2Result = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user2)
        );
        var anonymousResult = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreateAnonymousPrincipal()
        );

        Assert.Equal("user=" + user2, user2Result);
        Assert.Equal("user=anon", anonymousResult);
        Assert.Equal(
            3,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("my-summary")
        );

        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetPublicSummaryAsync(),
            principal: CreateAnonymousPrincipal()
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetPublicSummaryAsync(),
            principal: CreatePrincipal(user1)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetPublicSummaryAsync(),
            principal: CreatePrincipal(user2)
        );
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("public-summary")
        );
    }

    [Fact]
    public async Task Should_Isolate_Tenant_Caches_And_Invalidate_Only_Changed_Tenant()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var bookA = Guid.NewGuid();
        var bookB = Guid.NewGuid();

        await SeedBookAsync(app, bookA, "Book A", tenantA);
        await SeedBookAsync(app, bookB, "Book B", tenantB);

        var listA = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("tenant"),
            tenantA
        );
        var listB = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("tenant"),
            tenantB
        );

        Assert.Contains("Book A", listA);
        Assert.DoesNotContain("Book B", listA);
        Assert.Contains("Book B", listB);
        Assert.DoesNotContain("Book A", listB);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );

        await InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository = services.GetRequiredService<IRepository<CacheBook, Guid>>();
                var book = await repository.GetAsync(bookA);
                book.Name = "Book A Updated";
                await repository.UpdateAsync(book, autoSave: true);
                return true;
            },
            tenantA
        );

        var listAAfter = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("tenant"),
            tenantA
        );
        Assert.Contains("Book A Updated", listAAfter);
        Assert.Equal(
            3,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );

        var listBAfter = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("tenant"),
            tenantB
        );
        Assert.Contains("Book B", listBAfter);
        Assert.Equal(
            3,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );
    }

    [Fact]
    public async Task Should_Invalidate_Shared_Entity_Across_All_Tenants()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var sharedId = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        await SeedSharedItemAsync(app, sharedId, "Shared One");

        var listA = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetSharedItemsAsync(),
            tenantA
        );
        var listB = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetSharedItemsAsync(),
            tenantB
        );
        Assert.Equal("Shared One", listA);
        Assert.Equal("Shared One", listB);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("shared-items")
        );

        await InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository =
                    services.GetRequiredService<IRepository<CacheSharedItem, Guid>>();
                var item = await repository.GetAsync(sharedId);
                item.Name = "Shared Updated";
                await repository.UpdateAsync(item, autoSave: true);
                return true;
            }
        );

        Assert.Equal(
            "Shared Updated",
            await InUnitOfWorkAsync(
                app,
                services =>
                    services.GetRequiredService<ICacheBookService>().GetSharedItemsAsync(),
                tenantA
            )
        );
        Assert.Equal(
            "Shared Updated",
            await InUnitOfWorkAsync(
                app,
                services =>
                    services.GetRequiredService<ICacheBookService>().GetSharedItemsAsync(),
                tenantB
            )
        );
        Assert.Equal(
            4,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("shared-items")
        );
    }

    [Fact]
    public async Task Should_Invalidate_Entity_Scope_Only_For_Changed_Key()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var book1 = Guid.NewGuid();
        var book2 = Guid.NewGuid();
        await SeedBookAsync(app, book1, "Book One");
        await SeedBookAsync(app, book2, "Book Two");

        var first = await InUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetBookAsync(book1)
        );
        var second = await InUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetBookAsync(book2)
        );
        Assert.Equal("Book One", first.Name);
        Assert.Equal("Book Two", second.Name);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("get-book")
        );

        await InUnitOfWorkAsync(
            app,
            async services =>
            {
                var repository = services.GetRequiredService<IRepository<CacheBook, Guid>>();
                var book = await repository.GetAsync(book1);
                book.Name = "Book One Updated";
                await repository.UpdateAsync(book, autoSave: true);
                return true;
            }
        );

        var book1After = await InUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetBookAsync(book1)
        );
        Assert.Equal("Book One Updated", book1After.Name);
        Assert.Equal(
            3,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("get-book")
        );

        var book2After = await InUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetBookAsync(book2)
        );
        Assert.Equal("Book Two", book2After.Name);
        Assert.Equal(
            3,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("get-book")
        );
    }

    [Fact]
    public async Task Should_Not_Persist_Cache_Writes_When_Unit_Of_Work_Does_Not_Complete()
    {
        using var app = CreateApp<CacheMethodTestModule>();

        await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("rollback"),
            complete: false,
            transactional: false
        );

        var normal = await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("rollback")
        );
        Assert.StartsWith("rollback:", normal);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );
    }

    [Fact]
    public async Task Unit_Of_Work_Should_Use_Local_Cache_And_Not_Write_After_Rollback()
    {
        using var app = CreateApp<CacheMethodTestModule>();

        await InUnitOfWorkAsync(
            app,
            async services =>
            {
                var service = services.GetRequiredService<ICacheBookService>();
                var first = await service.GetBookListAsync("local");
                var second = await service.GetBookListAsync("local");
                Assert.Equal(first, second);
                return first;
            },
            complete: false,
            transactional: false
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );

        await InUnitOfWorkAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetBookListAsync("local")
        );
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("book-list")
        );
    }

    [Fact]
    public async Task Should_Propagate_Method_Exceptions_Without_Caching_Or_Counting_Cache_Errors()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var metrics = app.ServiceProvider.GetRequiredService<IAutoCacheMetrics>();
        metrics.Reset();

        await Assert.ThrowsAsync<UserFriendlyException>(() =>
            InScopeAsync(
                app,
                services =>
                    services.GetRequiredService<ICacheBookService>().GetThrowingAsync(true)
            )
        );
        await Assert.ThrowsAsync<UserFriendlyException>(() =>
            InScopeAsync(
                app,
                services =>
                    services.GetRequiredService<ICacheBookService>().GetThrowingAsync(true)
            )
        );

        var counter = app.ServiceProvider.GetRequiredService<CacheCallCounter>();
        Assert.Equal(2, counter.Get("throwing"));
        var statistics = metrics.GetStatistics();
        Assert.Equal(2, statistics.TotalMisses);
        Assert.Equal(0, statistics.TotalHits);
        Assert.Equal(0, statistics.TotalErrors);
    }

    [Fact]
    public async Task Should_Ignore_Marked_Arguments_And_Cancellation_Tokens_And_Separate_Overloads()
    {
        using var app = CreateApp<CacheMethodTestModule>();

        var first = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>()
                    .GetByArgsAsync("same", "first", CancellationToken.None)
        );
        var second = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>()
                    .GetByArgsAsync("same", "second", new CancellationToken(true))
        );
        Assert.Equal(first, second);
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("by-args")
        );

        var different = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>()
                    .GetByArgsAsync("different", "first")
        );
        Assert.NotEqual(first, different);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("by-args")
        );

        var intResult = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetOverloadAsync(1)
        );
        var stringResult = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetOverloadAsync("1")
        );
        Assert.Equal("int:1", intResult);
        Assert.Equal("string:1", stringResult);
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("overload-int")
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("overload-string")
        );

        var longValue = new string('x', 400);
        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetLongKeyAsync(longValue)
        );
        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICacheBookService>().GetLongKeyAsync(longValue)
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("long-key")
        );
    }

    [Fact]
    public async Task Should_Intercept_Interface_Attribute_And_Manual_Manager_Api()
    {
        using var app = CreateApp<CacheMethodTestModule>();

        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICachedInterfaceService>().GetAsync("iface")
        );
        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<ICachedInterfaceService>().GetAsync("iface")
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("interface")
        );

        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<IManualCacheService>().GetManualAsync("manual")
        );
        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<IManualCacheService>().GetManualAsync("manual")
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("manual")
        );

        await InScopeAsync(
            app,
            async services =>
            {
                await services.GetRequiredService<IAutoCacheManager>()
                    .InvalidateAsync<CacheBook>();
                return true;
            }
        );

        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<IManualCacheService>().GetManualAsync("manual")
        );
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("manual")
        );
    }

    [Fact]
    public async Task Should_Enforce_Authorization_Before_Cache_Lookup()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var userId = Guid.NewGuid();

        await Assert.ThrowsAsync<AbpAuthorizationException>(() =>
            InScopeAsync(
                app,
                services =>
                    services.GetRequiredService<IAuthorizedCacheService>().GetSecureAsync("a"),
                principal: CreateAnonymousPrincipal()
            )
        );

        var result = await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<IAuthorizedCacheService>().GetSecureAsync("a"),
            principal: CreatePrincipal(userId)
        );
        Assert.Equal("secure:a", result);

        await InScopeAsync(
            app,
            services =>
                services.GetRequiredService<IAuthorizedCacheService>().GetSecureAsync("a"),
            principal: CreatePrincipal(userId)
        );
        Assert.Equal(
            1,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("authorized")
        );

        await Assert.ThrowsAsync<AbpAuthorizationException>(() =>
            InScopeAsync(
                app,
                services =>
                    services.GetRequiredService<IAuthorizedCacheService>().GetSecureAsync("a"),
                principal: CreateAnonymousPrincipal()
            )
        );
    }

    [Fact]
    public Task Should_Retain_Default_Cache_Expiration_Options()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var options = app.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<AutoCacheOptions>>()
            .Value;
        Assert.True(options.Enabled);
        Assert.True(options.EnableMetrics);
        Assert.True(options.EnableLogging);
        Assert.Equal(300000, options.DefaultAbsoluteExpirationRelativeToNow);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Should_Record_Metrics_For_Hits_And_Misses()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var metrics = app.ServiceProvider.GetRequiredService<IAutoCacheMetrics>();
        metrics.Reset();
        var user = Guid.NewGuid();

        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(Guid.NewGuid())
        );

        var statistics = metrics.GetStatistics();
        Assert.Equal(3, statistics.TotalOperations);
        Assert.Equal(2, statistics.TotalMisses);
        Assert.Equal(1, statistics.TotalHits);
        Assert.Equal(0, statistics.TotalErrors);
        Assert.Equal(100d / 3, statistics.HitRate, 3);
    }

    [Fact]
    public async Task Should_Log_Without_Enabling_Metrics()
    {
        using var app = CreateApp<LoggingOnlyCacheTestModule>();
        var provider = app.ServiceProvider.GetRequiredService<TestLoggerProvider>();
        var user = Guid.NewGuid();

        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );

        Assert.Contains(provider.Messages, message => message.Contains("Method cache MISS"));
        Assert.Contains(provider.Messages, message => message.Contains("Method cache HIT"));
        Assert.Equal(
            0,
            app.ServiceProvider.GetRequiredService<IAutoCacheMetrics>()
                .GetStatistics()
                .TotalOperations
        );
    }

    [Fact]
    public async Task Should_Auto_Register_Invalidation_Handler()
    {
        using var app = CreateApp<CacheMethodTestModule>();
        var handlers = app.ServiceProvider
            .GetServices<ILocalEventHandler<EntityChangedEventData<CacheBook>>>()
            .ToList();

        Assert.Contains(
            handlers,
            handler => handler is AutoCacheInvalidationHandler<CacheBook>
        );
    }

    [Fact]
    public async Task Should_Respect_Disabled_Option()
    {
        using var app = CreateApp<DisabledCacheTestModule>();
        var user = Guid.NewGuid();

        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("my-summary")
        );
    }

    [Fact]
    public async Task Should_Fallback_To_Method_When_Cache_Fails()
    {
        using var app = CreateApp<FailingCacheTestModule>();
        var user = Guid.NewGuid();

        var result1 = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );
        var result2 = await InScopeAsync(
            app,
            services => services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
            principal: CreatePrincipal(user)
        );

        Assert.Equal("user=" + user, result1);
        Assert.Equal(result1, result2);
        Assert.Equal(
            2,
            app.ServiceProvider.GetRequiredService<CacheCallCounter>().Get("my-summary")
        );
    }

    [Fact]
    public async Task Should_Throw_Cache_Errors_When_ThrowOnError_Is_Enabled()
    {
        using var app = CreateApp<ThrowOnErrorCacheTestModule>();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            InScopeAsync(
                app,
                services =>
                    services.GetRequiredService<ICacheBookService>().GetMySummaryAsync(),
                principal: CreatePrincipal(Guid.NewGuid())
            )
        );
    }
}
