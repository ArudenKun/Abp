using Hangfire;

namespace Volo.Abp.AspNet.Hangfire;

public class AbpHangfireBackgroundJobServer
{
    public BackgroundJobServer? HangfireJobServer { get; }

    public AbpHangfireBackgroundJobServer(BackgroundJobServer? hangfireJobServer)
    {
        HangfireJobServer = hangfireJobServer;
    }
}
