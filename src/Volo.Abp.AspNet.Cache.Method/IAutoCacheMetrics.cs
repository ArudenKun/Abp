using System;

namespace Volo.Abp.AspNet.Cache.Method;

public interface IAutoCacheMetrics
{
    void RecordHit(string cacheKey);

    void RecordMiss(string cacheKey);

    void RecordError(string cacheKey, Exception exception);

    AutoCacheStatistics GetStatistics();

    void Reset();
}
