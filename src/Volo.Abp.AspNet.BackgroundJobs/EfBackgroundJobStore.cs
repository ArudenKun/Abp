using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Volo.Abp.BackgroundJobs;

public class EfBackgroundJobStore<TDbContext> : IBackgroundJobStore
    where TDbContext : DbContext
{
    private readonly IDbContextProvider<TDbContext> _dbContextProvider;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IClock _clock;

    public EfBackgroundJobStore(
        IDbContextProvider<TDbContext> dbContextProvider,
        IUnitOfWorkManager unitOfWorkManager,
        IClock clock
    )
    {
        _dbContextProvider = Check.NotNull(dbContextProvider, nameof(dbContextProvider));
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        _clock = Check.NotNull(clock, nameof(clock));
    }

    public virtual async Task<BackgroundJobInfo> FindAsync(Guid id)
    {
        return (await _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            return await dbContext
                .Set<BackgroundJobInfo>()
                .FirstOrDefaultAsync(job => job.Id == id);
        }))!;
    }

    public virtual Task InsertAsync(BackgroundJobInfo jobInfo)
    {
        Check.NotNull(jobInfo, nameof(jobInfo));

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            dbContext.Set<BackgroundJobInfo>().Add(jobInfo);
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<List<BackgroundJobInfo>> GetWaitingJobsAsync(
        string? applicationName,
        int maxResultCount
    )
    {
        return GetWaitingJobsAsync(applicationName, maxResultCount, null);
    }

    public virtual Task<List<BackgroundJobInfo>> GetWaitingJobsAsync(
        string? applicationName,
        int maxResultCount,
        BackgroundJobNameFilter? jobNameFilter
    )
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var now = _clock.Now;
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            var query = dbContext
                .Set<BackgroundJobInfo>()
                .Where(job =>
                    job.ApplicationName == applicationName &&
                    !job.IsAbandoned &&
                    job.CompletionTime == null &&
                    job.NextTryTime <= now
                );

            if (jobNameFilter != null)
            {
                if (jobNameFilter.Mode == BackgroundJobNameFilterMode.Include)
                {
                    var names = jobNameFilter.JobNames;
                    query = query.Where(job => names.Contains(job.JobName));
                }
                else if (jobNameFilter.Mode == BackgroundJobNameFilterMode.Exclude)
                {
                    var names = jobNameFilter.JobNames;
                    query = query.Where(job => !names.Contains(job.JobName));
                }
            }

            return await query
                .OrderByDescending(job => job.Priority)
                .ThenBy(job => job.TryCount)
                .ThenBy(job => job.NextTryTime)
                .Take(maxResultCount)
                .ToListAsync();
        });
    }

    public virtual Task DeleteAsync(Guid jobId)
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            var job = await dbContext
                .Set<BackgroundJobInfo>()
                .FirstOrDefaultAsync(x => x.Id == jobId);
            if (job != null)
            {
                dbContext.Set<BackgroundJobInfo>().Remove(job);
                await _unitOfWorkManager.Current!.SaveChangesAsync();
            }
        });
    }

    public virtual Task<int> DeleteAsync(
        string? applicationName,
        DateTime completedBefore,
        int maxCount,
        CancellationToken cancellationToken = default
    )
    {
        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync(cancellationToken);
            var jobs = await dbContext
                .Set<BackgroundJobInfo>()
                .Where(job =>
                    job.ApplicationName == applicationName &&
                    job.CompletionTime != null &&
                    job.CompletionTime < completedBefore
                )
                .OrderBy(job => job.CompletionTime)
                .Take(maxCount)
                .ToListAsync(cancellationToken);

            dbContext.Set<BackgroundJobInfo>().RemoveRange(jobs);
            if (jobs.Count > 0)
            {
                await _unitOfWorkManager.Current!.SaveChangesAsync(cancellationToken);
            }

            return jobs.Count;
        });
    }

    public virtual Task UpdateAsync(BackgroundJobInfo jobInfo)
    {
        Check.NotNull(jobInfo, nameof(jobInfo));

        return _unitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            var set = dbContext.Set<BackgroundJobInfo>();
            var entry = dbContext.Entry(jobInfo);
            if (entry.State == EntityState.Detached)
            {
                set.Attach(jobInfo);
            }

            entry.State = EntityState.Modified;
            await _unitOfWorkManager.Current!.SaveChangesAsync();
        });
    }
}
