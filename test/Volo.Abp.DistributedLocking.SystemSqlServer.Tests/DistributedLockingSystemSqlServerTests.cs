using System;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using Medallion.Threading;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Xunit;

namespace Volo.Abp.DistributedLocking.SystemSqlServer.Tests;

[DependsOn(
    typeof(AbpDistributedLockingSystemSqlServerModule),
    typeof(AbpAutofacModule)
)]
public class DistributedLockingSystemSqlServerTestModule : AbpModule
{
    public static string? ConnectionString { get; set; }

    public static string? KeyPrefix { get; set; }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpDistributedLockingSystemSqlServerOptions>(options =>
        {
            options.ConnectionString = ConnectionString;
        });

        if (KeyPrefix != null)
        {
            Configure<AbpDistributedLockOptions>(options =>
            {
                options.KeyPrefix = KeyPrefix;
            });
        }
    }
}

public class DistributedLockingSystemSqlServerTests
{
    private const string MasterConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true;Pooling=false";

    [Fact]
    public async Task Should_Acquire_Contend_Timeout_Cancel_And_Release()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        var name = NewLockName();
        var provider1 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);
        var provider2 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);

        var first = await provider1.CreateLock(name).TryAcquireAsync();
        Assert.NotNull(first);

        var contended = await provider2.CreateLock(name).TryAcquireAsync(TimeSpan.Zero);
        Assert.Null(contended);

        await Assert.ThrowsAsync<TimeoutException>(async () =>
        {
            await provider2.CreateLock(name).AcquireAsync(TimeSpan.FromMilliseconds(150));
        });

        using (var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await provider2.CreateLock(name).TryAcquireAsync(
                    TimeSpan.FromSeconds(10),
                    cancellationTokenSource.Token
                );
            });
        }

        await first!.DisposeAsync();
        await first.DisposeAsync();

        var second = await provider2.CreateLock(name).TryAcquireAsync(TimeSpan.Zero);
        Assert.NotNull(second);
        await second!.DisposeAsync();
    }

    [Fact]
    public void Should_Support_Synchronous_Acquire_And_Timeout()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        var name = NewLockName();
        var provider1 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);
        var provider2 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);

        using var first = provider1.CreateLock(name).TryAcquire();
        Assert.NotNull(first);

        Assert.Null(provider2.CreateLock(name).TryAcquire(TimeSpan.Zero));
        Assert.Throws<TimeoutException>(() =>
            provider2.CreateLock(name).Acquire(TimeSpan.FromMilliseconds(150))
        );
    }

    [Fact]
    public async Task Connection_Loss_Should_Release_Lock_And_Cancel_HandleLostToken()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        var name = NewLockName();
        var provider1 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);
        var provider2 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);

        var first = (SystemSqlServerDistributedLockHandle)(await provider1
            .CreateLock(name)
            .TryAcquireAsync())!;
        Assert.False(first.HandleLostToken.IsCancellationRequested);

        first.Connection.Close();

        Assert.True(first.HandleLostToken.IsCancellationRequested);

        var second = await provider2.CreateLock(name).TryAcquireAsync(TimeSpan.Zero);
        Assert.NotNull(second);

        await second!.DisposeAsync();
        await first.DisposeAsync();
    }

    [Fact]
    public async Task Long_Lock_Names_Should_Be_Normalized_Deterministically()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        var longName = new string('L', 300) + Guid.NewGuid().ToString("N");
        var provider1 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);
        var provider2 = new SystemSqlServerDistributedLockProvider(MasterConnectionString);

        var lock1 = provider1.CreateLock(longName);
        var lock2 = provider2.CreateLock(longName);
        var differentLock = provider1.CreateLock(longName + "x");

        Assert.True(lock1.Name.Length <= SystemSqlServerDistributedLock.MaxResourceNameLength);
        Assert.Equal(lock1.Name, lock2.Name);
        Assert.NotEqual(lock1.Name, differentLock.Name);

        var first = await lock1.TryAcquireAsync();
        Assert.NotNull(first);
        Assert.Null(await lock2.TryAcquireAsync(TimeSpan.Zero));

        var different = await differentLock.TryAcquireAsync(TimeSpan.Zero);
        Assert.NotNull(different);

        await first!.DisposeAsync();
        await different!.DisposeAsync();
    }

    [Fact]
    public async Task Module_Should_Register_Provider_And_Honor_Abp_KeyPrefix()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        DistributedLockingSystemSqlServerTestModule.ConnectionString = MasterConnectionString;
        DistributedLockingSystemSqlServerTestModule.KeyPrefix = "abp-test:";
        try
        {
            using var app = AbpApplicationFactory.Create<DistributedLockingSystemSqlServerTestModule>();
            app.Initialize();

            var lockName = NewLockName();
            var distributedLock = app.ServiceProvider.GetRequiredService<IAbpDistributedLock>();
            var handle = await distributedLock.TryAcquireAsync(lockName);
            Assert.NotNull(handle);

            var rawProvider = new SystemSqlServerDistributedLockProvider(MasterConnectionString);
            var rawLockName = "abp-test:" + lockName;
            var rawHandle = await rawProvider.CreateLock(rawLockName).TryAcquireAsync(TimeSpan.Zero);
            Assert.Null(rawHandle);

            await handle!.DisposeAsync();

            rawHandle = await rawProvider.CreateLock(rawLockName).TryAcquireAsync(TimeSpan.Zero);
            Assert.NotNull(rawHandle);
            await rawHandle!.DisposeAsync();
        }
        finally
        {
            DistributedLockingSystemSqlServerTestModule.ConnectionString = null;
            DistributedLockingSystemSqlServerTestModule.KeyPrefix = null;
        }
    }

    [Fact]
    public void Missing_Connection_String_Should_Report_Clear_Error()
    {
        DistributedLockingSystemSqlServerTestModule.ConnectionString = null;
        DistributedLockingSystemSqlServerTestModule.KeyPrefix = null;
        try
        {
            using var app = AbpApplicationFactory.Create<DistributedLockingSystemSqlServerTestModule>();
            app.Initialize();

            var exception = Assert.Throws<AbpException>(() =>
                app.ServiceProvider.GetRequiredService<IAbpDistributedLock>()
            );
            Assert.Contains("connection string", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DistributedLockingSystemSqlServerTestModule.ConnectionString = null;
            DistributedLockingSystemSqlServerTestModule.KeyPrefix = null;
        }
    }

    private static string NewLockName()
    {
        return "AbpDistributedLockTest:" + Guid.NewGuid().ToString("N");
    }

    private static bool IsLocalDbAvailable()
    {
        try
        {
            using var connection = new SqlConnection(MasterConnectionString);
            connection.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
