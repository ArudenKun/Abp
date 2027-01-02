using System.Data.Entity;

namespace Volo.Abp.BackgroundJobs;

public static class AbpBackgroundJobsModelBuilderExtensions
{
    public static void ConfigureBackgroundJobs(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var job = modelBuilder.Entity<BackgroundJobInfo>();
        job.ToTable("AbpBackgroundJobs");
        job.HasKey(x => x.Id);
        job.Property(x => x.ApplicationName).HasMaxLength(128);
        job.Property(x => x.JobName).IsRequired().HasMaxLength(128);
        job.Property(x => x.JobArgs).IsRequired();
        job.Property(x => x.Priority).IsRequired();
        job.HasIndex(x => new
        {
            x.ApplicationName,
            x.NextTryTime,
            x.IsAbandoned,
            x.CompletionTime
        });
    }
}
