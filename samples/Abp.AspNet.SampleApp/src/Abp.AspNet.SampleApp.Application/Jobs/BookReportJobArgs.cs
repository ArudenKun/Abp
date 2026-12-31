using Volo.Abp.BackgroundJobs;

namespace Abp.AspNet.SampleApp.Jobs;

[BackgroundJobName("BookReport")]
public class BookReportJobArgs
{
    public string? Email { get; set; }
}
