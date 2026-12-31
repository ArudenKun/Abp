using Volo.Abp.BackgroundWorkers;
using System;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

public class AbpHangfirePeriodicBackgroundWorkerAdapterOptions
{
    public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;

    public string? Queue { get; set; }
}
