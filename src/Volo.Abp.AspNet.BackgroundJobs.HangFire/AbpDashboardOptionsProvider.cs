using Volo.Abp.BackgroundJobs;
using System.Linq;
using System.Threading;
using Hangfire;
using Hangfire.Common;
using Hangfire.Dashboard;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.BackgroundJobs.Hangfire;

public class AbpDashboardOptionsProvider : ITransientDependency
{
    protected AbpBackgroundJobOptions AbpBackgroundJobOptions { get; }

    public AbpDashboardOptionsProvider(IOptions<AbpBackgroundJobOptions> abpBackgroundJobOptions)
    {
        AbpBackgroundJobOptions = abpBackgroundJobOptions.Value;
    }

    public virtual DashboardOptions Get()
    {
        return new DashboardOptions
        {
            DisplayNameFunc = (_, job) =>
            {
                var result = job.ToString();
                if (job.Args.Count == 3 && job.Args.Last() is CancellationToken)
                {
                    result = job.Args[1] is DynamicBackgroundJobArgs dynamicArgs
                        ? dynamicArgs.JobName
                        : AbpBackgroundJobOptions.GetJob(job.Args[1].GetType()).JobName;
                }

                return result;
            }
        };
    }
}
