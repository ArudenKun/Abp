using System;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheMetrics : IAutoCacheMetrics, ISingletonDependency
{
    private long _hits;
    private long _misses;
    private long _errors;

    protected ILogger<AutoCacheMetrics> Logger { get; }

    protected IOptions<AutoCacheOptions> Options { get; }

    public AutoCacheMetrics(
        ILogger<AutoCacheMetrics> logger,
        IOptions<AutoCacheOptions> options
    )
    {
        Logger = Check.NotNull(logger, nameof(logger));
        Options = Check.NotNull(options, nameof(options));
    }

    public virtual void RecordHit(string cacheKey)
    {
        if (Options.Value.EnableMetrics)
        {
            Interlocked.Increment(ref _hits);
        }

        if (Options.Value.EnableLogging)
        {
            Logger.LogDebug("Method cache HIT for key: {CacheKey}", cacheKey);
        }
    }

    public virtual void RecordMiss(string cacheKey)
    {
        if (Options.Value.EnableMetrics)
        {
            Interlocked.Increment(ref _misses);
        }

        if (Options.Value.EnableLogging)
        {
            Logger.LogDebug("Method cache MISS for key: {CacheKey}", cacheKey);
        }
    }

    public virtual void RecordError(string cacheKey, Exception exception)
    {
        if (Options.Value.EnableMetrics)
        {
            Interlocked.Increment(ref _errors);
        }

        if (Options.Value.EnableLogging)
        {
            Logger.LogWarning(
                exception,
                "Method cache ERROR for key: {CacheKey}",
                cacheKey
            );
        }
    }

    public virtual AutoCacheStatistics GetStatistics()
    {
        var hits = Interlocked.Read(ref _hits);
        var misses = Interlocked.Read(ref _misses);
        var errors = Interlocked.Read(ref _errors);
        var totalOperations = hits + misses;

        return new AutoCacheStatistics
        {
            TotalHits = hits,
            TotalMisses = misses,
            TotalErrors = errors,
            TotalOperations = totalOperations,
            HitRate = totalOperations > 0 ? (double)hits / totalOperations * 100 : 0
        };
    }

    public virtual void Reset()
    {
        Interlocked.Exchange(ref _hits, 0);
        Interlocked.Exchange(ref _misses, 0);
        Interlocked.Exchange(ref _errors, 0);
    }
}
