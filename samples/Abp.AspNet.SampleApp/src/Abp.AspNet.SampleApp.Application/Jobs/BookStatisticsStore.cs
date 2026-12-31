using System;

namespace Abp.AspNet.SampleApp.Jobs;

public class BookStatisticsSnapshot
{
    public DateTimeOffset? LastWorkerRunTime { get; set; }

    public int? LastWorkerBookCount { get; set; }

    public DateTimeOffset? LastReportRunTime { get; set; }

    public int? LastReportBookCount { get; set; }

    public string? LastReportEmail { get; set; }
}

public class BookStatisticsStore : Volo.Abp.DependencyInjection.ISingletonDependency
{
    private readonly object _syncRoot = new object();
    private readonly BookStatisticsSnapshot _snapshot = new BookStatisticsSnapshot();

    public void RecordWorkerRun(int bookCount)
    {
        lock (_syncRoot)
        {
            _snapshot.LastWorkerRunTime = DateTimeOffset.UtcNow;
            _snapshot.LastWorkerBookCount = bookCount;
        }
    }

    public void RecordReportRun(int bookCount, string? email)
    {
        lock (_syncRoot)
        {
            _snapshot.LastReportRunTime = DateTimeOffset.UtcNow;
            _snapshot.LastReportBookCount = bookCount;
            _snapshot.LastReportEmail = email;
        }
    }

    public BookStatisticsSnapshot GetSnapshot()
    {
        lock (_syncRoot)
        {
            return new BookStatisticsSnapshot
            {
                LastWorkerRunTime = _snapshot.LastWorkerRunTime,
                LastWorkerBookCount = _snapshot.LastWorkerBookCount,
                LastReportRunTime = _snapshot.LastReportRunTime,
                LastReportBookCount = _snapshot.LastReportBookCount,
                LastReportEmail = _snapshot.LastReportEmail
            };
        }
    }
}
