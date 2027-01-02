using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Features;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.StandardParity.Tests;

public class StandardParityPersistenceTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<ParityTestModule>();
        app.Initialize();
        return app;
    }

    private static async Task WithUnitOfWorkAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task> action
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    [Fact]
    public async Task Feature_Management_Should_Persist_And_Read_Values()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var featureManagementStore = services.GetRequiredService<IFeatureManagementStore>();
            await featureManagementStore.SetAsync(
                TestFeatureDefinitionProvider.FeatureName,
                "true",
                "TestProvider",
                "test-key"
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var featureManagementStore = services.GetRequiredService<IFeatureManagementStore>();
            Assert.Equal(
                "true",
                await featureManagementStore.GetOrNullAsync(
                    TestFeatureDefinitionProvider.FeatureName,
                    "TestProvider",
                    "test-key"
                )
            );

            await featureManagementStore.DeleteAsync(
                TestFeatureDefinitionProvider.FeatureName,
                "TestProvider",
                "test-key"
            );
            Assert.Null(
                await featureManagementStore.GetOrNullAsync(
                    TestFeatureDefinitionProvider.FeatureName,
                    "TestProvider",
                    "test-key"
                )
            );
        });
    }

    [Fact]
    public async Task Database_Blob_Storing_Should_Save_Get_Exists_And_Delete()
    {
        using var app = CreateApp();
        var payload = Encoding.UTF8.GetBytes("database blob");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var container = services.GetRequiredService<IBlobContainer<ParityTestBlobContainer>>();
            Assert.False(await container.ExistsAsync("sample.txt"));
            await container.SaveAsync("sample.txt", payload);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var container = services.GetRequiredService<IBlobContainer<ParityTestBlobContainer>>();
            Assert.True(await container.ExistsAsync("sample.txt"));
            Assert.Equal(payload, await container.GetAllBytesAsync("sample.txt"));
            Assert.True(await container.DeleteAsync("sample.txt"));
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var container = services.GetRequiredService<IBlobContainer<ParityTestBlobContainer>>();
            Assert.False(await container.ExistsAsync("sample.txt"));
        });
    }

    [Fact]
    public async Task Background_Job_Store_Should_Persist_And_Query_Jobs()
    {
        using var app = CreateApp();
        var jobId = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IBackgroundJobManager>();
            jobId = Guid.Parse(
                await manager.EnqueueAsync(new TestJobArgs { Value = "hello" }, BackgroundJobPriority.High)
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<IBackgroundJobStore>();
            var job = await store.FindAsync(jobId);
            Assert.NotNull(job);
            Assert.Equal("TestJob", job.JobName);
            Assert.Equal(BackgroundJobPriority.High, job.Priority);
            Assert.Contains("hello", job.JobArgs);

            var jobs = await store.GetWaitingJobsAsync(null, 10);
            Assert.Contains(jobs, item => item.Id == jobId);

            await store.DeleteAsync(jobId);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var store = services.GetRequiredService<IBackgroundJobStore>();
            Assert.Null(await store.FindAsync(jobId));
        });
    }
}
