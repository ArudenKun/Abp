using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Features;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.Mvc.Tests;

public sealed class TestState
{
    public Guid? TenantId { get; set; }

    public string? TenantName { get; set; }

    public string? CultureName { get; set; }

    public string? UICultureName { get; set; }

    public string? UserName { get; set; }

    public bool? HasCurrentUnitOfWork { get; set; }

    public bool? UnitOfWorkOptionsNull { get; set; }

    public bool? UnitOfWorkTransactional { get; set; }

    public bool? UnitOfWorkReserved { get; set; }

    public string? UnitOfWorkReservationName { get; set; }

    public Guid? ScopedDependencyId { get; set; }

    public ScopedTestDependency? ScopedDependency { get; set; }

    public IUnitOfWork? CapturedUnitOfWork { get; set; }

    public bool ActionExecuted { get; set; }

    public string? ModelName { get; set; }
}

public sealed class ScopedTestDependency : IDisposable
{
    public Guid Id { get; } = Guid.NewGuid();

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

public sealed class FakeFeatureChecker : IFeatureChecker
{
    private readonly HashSet<string> _enabled;

    public List<string> CheckedFeatures { get; } = new List<string>();

    public FakeFeatureChecker(params string[] enabled)
    {
        _enabled = new HashSet<string>(enabled, StringComparer.OrdinalIgnoreCase);
    }

    public Task<string?> GetOrNullAsync(string name)
    {
        CheckedFeatures.Add(name);
        return Task.FromResult<string?>(_enabled.Contains(name) ? "true" : null);
    }

    public Task<bool> IsEnabledAsync(string name)
    {
        CheckedFeatures.Add(name);
        return Task.FromResult(_enabled.Contains(name));
    }

    public Task<Dictionary<string, bool>> IsEnabledAsync(string[] names)
    {
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            CheckedFeatures.Add(name);
            result[name] = _enabled.Contains(name);
        }

        return Task.FromResult(result);
    }
}

public sealed class FakePermissionChecker : IPermissionChecker
{
    private readonly HashSet<string> _granted;

    public List<string> CheckedPermissions { get; } = new List<string>();

    public FakePermissionChecker(params string[] granted)
    {
        _granted = new HashSet<string>(granted, StringComparer.OrdinalIgnoreCase);
    }

    public Task<bool> IsGrantedAsync(string permissionName)
    {
        CheckedPermissions.Add(permissionName);
        return Task.FromResult(_granted.Contains(permissionName));
    }

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? user, string permissionName)
    {
        return IsGrantedAsync(permissionName);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
    {
        var result = new MultiplePermissionGrantResult();

        foreach (var name in names)
        {
            CheckedPermissions.Add(name);
            result.Result[name] = _granted.Contains(name)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Prohibited;
        }

        return Task.FromResult(result);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? user, string[] names)
    {
        return IsGrantedAsync(names);
    }
}

public sealed class RecordingExceptionNotifier : IExceptionNotifier
{
    public List<ExceptionNotificationContext> Contexts { get; } = new List<ExceptionNotificationContext>();

    public Task NotifyAsync(ExceptionNotificationContext context)
    {
        Contexts.Add(context);
        return Task.CompletedTask;
    }
}

public sealed class RecordingAuditingStore : IAuditingStore
{
    private readonly List<AuditLogInfo> _logs = new List<AuditLogInfo>();

    public IReadOnlyList<AuditLogInfo> Logs
    {
        get
        {
            lock (_logs)
            {
                return _logs.ToArray();
            }
        }
    }

    public Task SaveAsync(AuditLogInfo auditInfo)
    {
        lock (_logs)
        {
            _logs.Add(auditInfo);
        }

        return Task.CompletedTask;
    }
}

public sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly List<RecordedLogEntry> _entries = new List<RecordedLogEntry>();

    public IReadOnlyList<RecordedLogEntry> Entries
    {
        get
        {
            lock (_entries)
            {
                return _entries.ToArray();
            }
        }
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new RecordingLogger(categoryName, this);
    }

    public void Dispose()
    {
    }

    private void Add(RecordedLogEntry entry)
    {
        lock (_entries)
        {
            _entries.Add(entry);
        }
    }

    public sealed class RecordingLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly RecordingLoggerProvider _provider;

        public RecordingLogger(string categoryName, RecordingLoggerProvider provider)
        {
            _categoryName = categoryName;
            _provider = provider;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            return NullScope.Instance;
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
            Func<TState, Exception?, string> formatter)
        {
            _provider.Add(new RecordedLogEntry(
                _categoryName,
                logLevel,
                formatter(state, exception),
                exception
            ));
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new NullScope();

        public void Dispose()
        {
        }
    }
}

public sealed class RecordedLogEntry
{
    public string CategoryName { get; }

    public LogLevel LogLevel { get; }

    public string Message { get; }

    public Exception? Exception { get; }

    public RecordedLogEntry(string categoryName, LogLevel logLevel, string message, Exception? exception)
    {
        CategoryName = categoryName;
        LogLevel = logLevel;
        Message = message;
        Exception = exception;
    }
}

public static class TestPrincipals
{
    public static ClaimsPrincipal CreateAuthenticated(string userName = "alice")
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "user-1"),
                new Claim(ClaimTypes.Name, userName)
            },
            authenticationType: "TestAuth",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role
        );

        return new ClaimsPrincipal(identity);
    }

    public static ClaimsPrincipal CreateAnonymous()
    {
        return new ClaimsPrincipal(new ClaimsIdentity());
    }
}
