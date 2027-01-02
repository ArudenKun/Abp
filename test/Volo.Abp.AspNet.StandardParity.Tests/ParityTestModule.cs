using System.Data.Common;
using System.Data.Entity;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.StandardParity.Tests;

[DisableConventionalRegistration]
public class ParityDbContext : AbpDbContext<ParityDbContext>
{
    public ParityDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureFeatureManagement();
        modelBuilder.ConfigureBlobStoring();
        modelBuilder.ConfigureBackgroundJobs();
    }
}

public class TestFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public const string FeatureName = "Test.Feature";

    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup("Test", new FixedLocalizableString("Test"));
        group.AddFeature(
            FeatureName,
            defaultValue: "false",
            displayName: new FixedLocalizableString("Test feature")
        );
    }
}

[BackgroundJobName("TestJob")]
public class TestJobArgs
{
    public string Value { get; set; } = string.Empty;
}

[BlobContainerName("parity-test")]
public class ParityTestBlobContainer
{
}

public class TestBackgroundJob : AsyncBackgroundJob<TestJobArgs>
{
    public override Task ExecuteAsync(TestJobArgs args)
    {
        return Task.CompletedTask;
    }
}

[DependsOn(
    typeof(AbpAspNetBackgroundJobsModule),
    typeof(AbpAspNetBlobStoringDatabaseModule),
    typeof(AbpAspNetFeatureManagementModule),
    typeof(AbpEntityFrameworkModule)
)]
public class ParityTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<ParityDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IFeatureDefinitionRecordRepository, EfFeatureDefinitionRecordRepository<ParityDbContext>>();
        context.Services.AddTransient<IFeatureGroupDefinitionRecordRepository, EfFeatureGroupDefinitionRecordRepository<ParityDbContext>>();
        context.Services.AddTransient<IFeatureValueRepository, EfFeatureValueRepository<ParityDbContext>>();
        context.Services.AddTransient<IDatabaseBlobContainerRepository, EfDatabaseBlobContainerRepository<ParityDbContext>>();
        context.Services.AddTransient<IDatabaseBlobRepository, EfDatabaseBlobRepository<ParityDbContext>>();
        context.Services.Replace(
            new ServiceDescriptor(
                typeof(IBackgroundJobStore),
                typeof(EfBackgroundJobStore<ParityDbContext>),
                ServiceLifetime.Transient
            )
        );

        Configure<AbpBackgroundJobOptions>(options =>
        {
            options.IsJobExecutionEnabled = false;
        });

        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.Configure<ParityTestBlobContainer>(container =>
            {
                container.UseDatabase();
            });
        });
    }
}
