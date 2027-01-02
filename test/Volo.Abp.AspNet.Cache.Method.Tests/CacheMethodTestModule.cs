using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.Entity;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Cache.Method.Tests;

public class CacheBook : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private string? _extraPropertiesJson;

    public string? ExtraPropertiesJson
    {
        get => _extraPropertiesJson;
        set
        {
            if (string.Equals(_extraPropertiesJson, value, StringComparison.Ordinal))
            {
                return;
            }

            _extraPropertiesJson = value;
            this.LoadExtraPropertiesFromJson(value);
        }
    }

    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    protected CacheBook()
    {
    }

    public CacheBook(Guid id, string name, Guid? tenantId = null)
        : base(id)
    {
        Name = name;
        TenantId = tenantId;
    }
}

public class CacheSharedItem : AuditedAggregateRoot<Guid>
{
    private string? _extraPropertiesJson;

    public string? ExtraPropertiesJson
    {
        get => _extraPropertiesJson;
        set
        {
            if (string.Equals(_extraPropertiesJson, value, StringComparison.Ordinal))
            {
                return;
            }

            _extraPropertiesJson = value;
            this.LoadExtraPropertiesFromJson(value);
        }
    }

    public string Name { get; set; } = string.Empty;

    protected CacheSharedItem()
    {
    }

    public CacheSharedItem(Guid id, string name)
        : base(id)
    {
        Name = name;
    }
}

public class CacheBookDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }
}

[DisableConventionalRegistration]
public class TestCacheDbContext : AbpDbContext<TestCacheDbContext>
{
    public DbSet<CacheBook> Books { get; set; } = null!;

    public DbSet<CacheSharedItem> SharedItems { get; set; } = null!;

    public TestCacheDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }
}

public class CacheCallCounter
{
    private readonly ConcurrentDictionary<string, int> _counts =
        new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

    public void Increment(string key)
    {
        _counts.AddOrUpdate(key, 1, (_, current) => current + 1);
    }

    public int Get(string key)
    {
        return _counts.TryGetValue(key, out var value) ? value : 0;
    }

    public void Reset()
    {
        _counts.Clear();
    }
}

public interface ICacheBookService
{
    Task<string> GetBookListAsync(string prefix);

    Task<string> GetMySummaryAsync();

    Task<string> GetPublicSummaryAsync();

    Task<CacheBookDto> GetBookAsync(Guid id);

    Task<string> GetThrowingAsync(bool shouldThrow);

    Task<string?> GetNullAsync();

    Task<string> GetSharedItemsAsync();

    Task<string> GetByArgsAsync(
        string value,
        [AutoCacheKeyIgnore] string ignored,
        CancellationToken cancellationToken = default
    );

    Task<string> GetOverloadAsync(int value);

    Task<string> GetOverloadAsync(string value);

    string GetSync(string value);

    Task<string> GetLongKeyAsync(string value);
}

public class CacheBookService : ICacheBookService, ITransientDependency
{
    private readonly IRepository<CacheBook, Guid> _bookRepository;
    private readonly IRepository<CacheSharedItem, Guid> _sharedItemRepository;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly CacheCallCounter _counter;

    public CacheBookService(
        IRepository<CacheBook, Guid> bookRepository,
        IRepository<CacheSharedItem, Guid> sharedItemRepository,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        CacheCallCounter counter
    )
    {
        _bookRepository = bookRepository;
        _sharedItemRepository = sharedItemRepository;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _counter = counter;
    }

    [Cache(typeof(CacheBook))]
    public virtual async Task<string> GetBookListAsync(string prefix)
    {
        _counter.Increment("book-list");
        var books = await _bookRepository.GetListAsync();
        var names = books.OrderBy(x => x.Name).Select(x => x.Name);
        return $"{prefix}:{string.Join(",", names)}|tenant={_currentTenant.Id}";
    }

    [Cache(typeof(CacheBook), Scope = AutoCacheScope.CurrentUser)]
    public virtual Task<string> GetMySummaryAsync()
    {
        _counter.Increment("my-summary");
        return Task.FromResult("user=" + (_currentUser.Id?.ToString() ?? "anon"));
    }

    [Cache(typeof(CacheBook), Scope = AutoCacheScope.AuthenticatedUser)]
    public virtual Task<string> GetPublicSummaryAsync()
    {
        _counter.Increment("public-summary");
        return Task.FromResult(_currentUser.IsAuthenticated ? "authenticated" : "anonymous");
    }

    [Cache(typeof(CacheBook), Scope = AutoCacheScope.Entity)]
    public virtual async Task<CacheBookDto> GetBookAsync(Guid id)
    {
        _counter.Increment("get-book");
        var book = await _bookRepository.GetAsync(id);
        return new CacheBookDto
        {
            Id = book.Id,
            Name = book.Name,
            TenantId = book.TenantId
        };
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetThrowingAsync(bool shouldThrow)
    {
        _counter.Increment("throwing");
        if (shouldThrow)
        {
            throw new UserFriendlyException("method failure");
        }

        return Task.FromResult("ok");
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string?> GetNullAsync()
    {
        _counter.Increment("null-result");
        return Task.FromResult<string?>(null);
    }

    [Cache(typeof(CacheSharedItem))]
    public virtual async Task<string> GetSharedItemsAsync()
    {
        _counter.Increment("shared-items");
        var items = await _sharedItemRepository.GetListAsync();
        return string.Join(",", items.OrderBy(x => x.Name).Select(x => x.Name));
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetByArgsAsync(
        string value,
        string ignored,
        CancellationToken cancellationToken = default
    )
    {
        _counter.Increment("by-args");
        return Task.FromResult("by-args:" + value + ":" + ignored);
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetOverloadAsync(int value)
    {
        _counter.Increment("overload-int");
        return Task.FromResult("int:" + value);
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetOverloadAsync(string value)
    {
        _counter.Increment("overload-string");
        return Task.FromResult("string:" + value);
    }

    [Cache(typeof(CacheBook))]
    public virtual string GetSync(string value)
    {
        _counter.Increment("sync");
        return "sync:" + value;
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetLongKeyAsync(string value)
    {
        _counter.Increment("long-key");
        return Task.FromResult("long:" + value.Length);
    }
}

public interface ICachedInterfaceService
{
    [Cache(typeof(CacheBook))]
    Task<string> GetAsync(string value);
}

public class CachedInterfaceService : ICachedInterfaceService
{
    private readonly CacheCallCounter _counter;

    public CachedInterfaceService(CacheCallCounter counter)
    {
        _counter = counter;
    }

    public virtual Task<string> GetAsync(string value)
    {
        _counter.Increment("interface");
        return Task.FromResult("interface:" + value);
    }
}

public interface IAuthorizedCacheService
{
    Task<string> GetSecureAsync(string value);
}

[Authorize]
public class AuthorizedCacheService : IAuthorizedCacheService, ITransientDependency
{
    private readonly CacheCallCounter _counter;

    public AuthorizedCacheService(CacheCallCounter counter)
    {
        _counter = counter;
    }

    [Cache(typeof(CacheBook))]
    public virtual Task<string> GetSecureAsync(string value)
    {
        _counter.Increment("authorized");
        return Task.FromResult("secure:" + value);
    }
}

public interface IManualCacheService
{
    Task<string> GetManualAsync(string value);
}

public class ManualCacheService : IManualCacheService, ITransientDependency
{
    private readonly IAutoCacheManager _autoCacheManager;
    private readonly CacheCallCounter _counter;

    public ManualCacheService(
        IAutoCacheManager autoCacheManager,
        CacheCallCounter counter
    )
    {
        _autoCacheManager = autoCacheManager;
        _counter = counter;
    }

    public virtual Task<string> GetManualAsync(string value)
    {
        return _autoCacheManager.GetOrAddAsync(
            this,
            () =>
            {
                _counter.Increment("manual");
                return Task.FromResult("manual:" + value);
            },
            new object?[] { value },
            invalidateOnEntities: new[] { typeof(CacheBook) },
            additionalCacheKey: "manual"
        );
    }
}

[DependsOn(
    typeof(AbpAspNetCacheMethodModule),
    typeof(AbpEntityFrameworkModule)
)]
public class CacheMethodTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<TestCacheDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddSingleton<CacheCallCounter>();
        context.Services.AddTransient<ICachedInterfaceService, CachedInterfaceService>();

        Configure<AutoCacheOptions>(options =>
        {
            options.EnableMetrics = true;
            options.EnableLogging = true;
            options.AddKeyParametersSelector<CacheBookDto>(dto => new object?[] { dto.Id });
        });
    }
}

[DependsOn(typeof(CacheMethodTestModule))]
public class DisabledCacheTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AutoCacheOptions>(options => options.Enabled = false);
    }
}

public class ThrowingDistributedCache : IDistributedCache
{
    public byte[]? Get(string key)
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public Task<byte[]?> GetAsync(
        string key,
        CancellationToken token = default
    )
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public void Refresh(string key)
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public Task RefreshAsync(string key, CancellationToken token = default)
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public void Remove(string key)
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public void Set(
        string key,
        byte[] value,
        DistributedCacheEntryOptions options
    )
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }

    public Task SetAsync(
        string key,
        byte[] value,
        DistributedCacheEntryOptions options,
        CancellationToken token = default
    )
    {
        throw new InvalidOperationException("Simulated distributed cache failure.");
    }
}

[DependsOn(typeof(CacheMethodTestModule))]
public class FailingCacheTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Singleton<IDistributedCache, ThrowingDistributedCache>()
        );
    }
}

[DependsOn(typeof(FailingCacheTestModule))]
public class ThrowOnErrorCacheTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AutoCacheOptions>(options => options.ThrowOnError = true);
    }
}

public class TestLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Messages { get; } = new ConcurrentQueue<string>();

    public ILogger CreateLogger(string categoryName)
    {
        return new TestLogger(Messages);
    }

    public void Dispose()
    {
    }

    private sealed class TestLogger : ILogger
    {
        private readonly ConcurrentQueue<string> _messages;

        public TestLogger(ConcurrentQueue<string> messages)
        {
            _messages = messages;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            _messages.Enqueue(formatter(state, exception));
        }
    }
}

[DependsOn(typeof(CacheMethodTestModule))]
public class LoggingOnlyCacheTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var provider = new TestLoggerProvider();
        context.Services.AddSingleton(provider);
        context.Services.AddSingleton<ILoggerProvider>(provider);
        context.Services.AddLogging(logging =>
            logging.AddFilter("Volo.Abp.AspNet.Cache.Method", LogLevel.Trace)
        );
        Configure<AutoCacheOptions>(options =>
        {
            options.EnableMetrics = false;
            options.EnableLogging = true;
        });
    }
}
