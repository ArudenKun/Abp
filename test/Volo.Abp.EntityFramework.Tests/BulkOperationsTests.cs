using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpEntityFrameworkModule)
)]
public class BulkTestAppModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<BulkSqlTestDbContext>(options =>
        {
            options.AddDefaultRepositories();
        });
    }
}

public class BulkGuidEntity : AggregateRoot<Guid>
{
    public string? Name { get; set; }

    public int? Count { get; set; }

    protected BulkGuidEntity()
    {
    }

    public BulkGuidEntity(Guid id, string? name = null, int? count = null)
        : base(id)
    {
        Name = name;
        Count = count;
    }
}

public class BulkIdentityEntity : Entity<int>
{
    public string? Name { get; set; }

    public int NameLength { get; set; }

    protected BulkIdentityEntity()
    {
    }

    public BulkIdentityEntity(string? name)
    {
        Name = name;
    }

    public BulkIdentityEntity(int id, string? name)
        : base(id)
    {
        Name = name;
    }
}

public class BulkSqlTestDbContext : AbpDbContext<BulkSqlTestDbContext>
{
    public DbSet<BulkGuidEntity> GuidEntities { get; set; } = null!;

    public DbSet<BulkIdentityEntity> IdentityEntities { get; set; } = null!;

    public BulkSqlTestDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: true)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var guidEntity = modelBuilder.Entity<BulkGuidEntity>();
        guidEntity.ToTable("BulkGuidEntities");
        guidEntity.HasKey(x => x.Id);
        guidEntity.Property(x => x.Name).HasMaxLength(128);

        var identityEntity = modelBuilder.Entity<BulkIdentityEntity>();
        identityEntity.ToTable("BulkIdentityEntities");
        identityEntity.HasKey(x => x.Id);
        identityEntity.Property(x => x.Id).HasDatabaseGeneratedOption(
            System.ComponentModel.DataAnnotations.Schema.DatabaseGeneratedOption.Identity
        );
        identityEntity.Property(x => x.Name).HasMaxLength(128);
        identityEntity.Property(x => x.NameLength).HasDatabaseGeneratedOption(
            System.ComponentModel.DataAnnotations.Schema.DatabaseGeneratedOption.Computed
        );
    }
}

public class BulkOperationsTests
{
    private const string MasterConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";

    [Fact]
    public async Task Bulk_Operations_Should_Work_On_SqlServer_LocalDb()
    {
        if (!IsLocalDbAvailable())
        {
            return;
        }

        var databaseName = "AbpBulkTest_" + Guid.NewGuid().ToString("N").Substring(0, 10);
        try
        {
            await CreateDatabaseAsync(databaseName);
            var connectionString = BuildConnectionString(databaseName);
            await CreateTablesAsync(connectionString);

            await TestDirectInsertUpdateMergeDeleteAsync(connectionString);
            await TestIdentityAndComputedInsertAsync(connectionString);
            await TestRepositoryBulkInsertAutoSaveAsync(connectionString);
            await TestBulkSaveChangesAsync(connectionString);
            await TestUnitOfWorkTransactionAsync(connectionString);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await DropDatabaseAsync(databaseName);
        }
    }

    [Fact]
    public async Task Bulk_Operations_Should_Reject_Non_SqlServer_Connections()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var context = new TestEfDbContext(connection);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => context.BulkInsertAsync(
                new[] { new Book(Guid.NewGuid(), "Unsupported") }
            )
        );
    }

    private static async Task TestDirectInsertUpdateMergeDeleteAsync(string connectionString)
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();

        using (var context = CreateContext(connectionString))
        {
            Assert.Equal(
                0,
                await context.BulkInsertAsync(Array.Empty<BulkGuidEntity>())
            );
        }

        using (var context = CreateContext(connectionString))
        {
            var inserted = await context.BulkInsertAsync(
                new[]
                {
                    new BulkGuidEntity(id1, "First", 1),
                    new BulkGuidEntity(id2, "Second", 2)
                }
            );
            Assert.Equal(2, inserted);
        }

        Assert.Equal(2L, await ExecuteScalarAsync<long>(
            connectionString,
            "SELECT COUNT(*) FROM [dbo].[BulkGuidEntities]"
        ));

        using (var context = CreateContext(connectionString))
        {
            var updated = await context.BulkUpdateAsync(
                new[] { new BulkGuidEntity(id1, "First Updated", 10) }
            );
            Assert.Equal(1, updated);
        }

        Assert.Equal(
            "First Updated",
            await ExecuteScalarAsync<string>(
                connectionString,
                $"SELECT [Name] FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id1}'"
            )
        );

        using (var context = CreateContext(connectionString))
        {
            var merge = await context.BulkMergeAsync(
                new[]
                {
                    new BulkGuidEntity(id1, "First Merged", 11),
                    new BulkGuidEntity(id3, "Third", 3)
                }
            );
            Assert.Equal(2, merge.RowsAffected);
            Assert.Equal(1, merge.RowsInserted);
            Assert.Equal(1, merge.RowsUpdated);
        }

        Assert.Equal(3L, await ExecuteScalarAsync<long>(
            connectionString,
            "SELECT COUNT(*) FROM [dbo].[BulkGuidEntities]"
        ));
        Assert.Equal(
            "First Merged",
            await ExecuteScalarAsync<string>(
                connectionString,
                $"SELECT [Name] FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id1}'"
            )
        );

        using (var context = CreateContext(connectionString))
        {
            var deleted = await context.BulkDeleteAsync(
                new[] { new BulkGuidEntity(id3), new BulkGuidEntity(id2) }
            );
            Assert.Equal(2, deleted);
        }

        Assert.Equal(1L, await ExecuteScalarAsync<long>(
            connectionString,
            "SELECT COUNT(*) FROM [dbo].[BulkGuidEntities]"
        ));
    }

    private static async Task TestIdentityAndComputedInsertAsync(string connectionString)
    {
        var entities = new[]
        {
            new BulkIdentityEntity("abc"),
            new BulkIdentityEntity("longer")
        };

        using (var context = CreateContext(connectionString))
        {
            var inserted = await context.BulkInsertAsync(entities);
            Assert.Equal(2, inserted);
        }

        Assert.True(entities[0].Id > 0);
        Assert.True(entities[1].Id > entities[0].Id);
        Assert.Equal(3, entities[0].NameLength);
        Assert.Equal(6, entities[1].NameLength);

        var keepIdentity = new[] { new BulkIdentityEntity(500, "kept") };
        using (var context = CreateContext(connectionString))
        {
            var inserted = await context.BulkInsertAsync(
                keepIdentity,
                options => options.KeepIdentity = true
            );
            Assert.Equal(1, inserted);
        }

        Assert.Equal(
            500L,
            await ExecuteScalarAsync<long>(
                connectionString,
                "SELECT [Id] FROM [dbo].[BulkIdentityEntities] WHERE [Name] = 'kept'"
            )
        );

        var existingEntity = entities[0];
        existingEntity.Name = "merged";
        var mergedEntity = new BulkIdentityEntity("new-merged");
        using (var context = CreateContext(connectionString))
        {
            var merge = await context.BulkMergeAsync(
                new[] { existingEntity, mergedEntity }
            );
            Assert.Equal(2, merge.RowsAffected);
            Assert.Equal(1, merge.RowsInserted);
            Assert.Equal(1, merge.RowsUpdated);
        }

        Assert.Equal(6, existingEntity.NameLength);
        Assert.True(mergedEntity.Id > 0);
        Assert.Equal(10, mergedEntity.NameLength);

        using (var context = CreateContext(connectionString))
        {
            var updated = await context.BulkUpdateAsync(
                new[] { new BulkIdentityEntity(existingEntity.Id, "updated") }
            );
            Assert.Equal(1, updated);
        }

        Assert.Equal(
            "updated",
            await ExecuteScalarAsync<string>(
                connectionString,
                $"SELECT [Name] FROM [dbo].[BulkIdentityEntities] WHERE [Id] = {existingEntity.Id}"
            )
        );
    }

    private static async Task TestRepositoryBulkInsertAutoSaveAsync(string connectionString)
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();

        using (var context = CreateContext(connectionString))
        {
            var repository = new EfRepository<BulkSqlTestDbContext, BulkGuidEntity, Guid>(
                new TestDbContextProvider<BulkSqlTestDbContext>(context)
            );

            var queued = await repository.BulkInsertAsync(
                new[] { new BulkGuidEntity(id1, "Queued", 1) },
                autoSave: false
            );
            Assert.Equal(1, queued);
            Assert.Equal(0L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id1}'"
            ));

            var flushed = await context.SaveChangesAsync();
            Assert.Equal(1, flushed);
            Assert.Equal(1L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id1}'"
            ));

            var queuedWithOptions = await repository.BulkInsertAsync(
                new[] { new BulkGuidEntity(id2, "Queued With Options", 2) },
                new AbpBulkInsertOptions<BulkGuidEntity> { BatchSize = 1 }
            );
            Assert.Equal(1, queuedWithOptions);
            Assert.Equal(0L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id2}'"
            ));
            await context.SaveChangesAsync();
            Assert.Equal(1L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id2}'"
            ));

            var id3 = Guid.NewGuid();
            var inserted = await repository.BulkInsertAsync(
                new[] { new BulkGuidEntity(id3, "Immediate", 3) },
                true,
                new AbpBulkInsertOptions<BulkGuidEntity> { BatchSize = 1 }
            );
            Assert.Equal(1, inserted);
            Assert.Equal(1L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id3}'"
            ));

            var id4 = Guid.NewGuid();
            var id5 = Guid.NewGuid();
            await repository.BulkInsertAsync(
                new[] { new BulkGuidEntity(id4, "Queued For BulkSaveChanges", 4) },
                autoSave: false
            );
            context.GuidEntities.Add(new BulkGuidEntity(id5, "Tracked For BulkSaveChanges", 5));
            var combined = await context.BulkSaveChangesAsync();
            Assert.Equal(2, combined);
            Assert.False(context.ChangeTracker.HasChanges());
            Assert.Equal(1L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id4}'"
            ));
            Assert.Equal(1L, await ExecuteScalarAsync<long>(
                connectionString,
                $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id5}'"
            ));

            await repository.BulkUpdateAsync(
                new[] { new BulkGuidEntity(id3, "Queued Update", 4) },
                autoSave: false
            );
            Assert.Equal(
                "Immediate",
                await ExecuteScalarAsync<string>(
                    connectionString,
                    $"SELECT [Name] FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id3}'"
                )
            );
            await context.SaveChangesAsync();
            Assert.Equal(
                "Queued Update",
                await ExecuteScalarAsync<string>(
                    connectionString,
                    $"SELECT [Name] FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{id3}'"
                )
            );
        }
    }

    private static async Task TestUnitOfWorkTransactionAsync(string connectionString)
    {
        var rolledBackId = Guid.NewGuid();

        using var app = AbpApplicationFactory.Create<BulkTestAppModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddTransient<DbConnection>(
                _ => new SqlConnection(connectionString)
            );
        });
        app.Initialize();

        var unitOfWorkManager = app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using (var uow = unitOfWorkManager.Begin(
            new AbpUnitOfWorkOptions { IsTransactional = true }
        ))
        {
            var repository = app.ServiceProvider.GetRequiredService<
                IRepository<BulkGuidEntity, Guid>
            >();
            await repository.BulkInsertAsync(
                new[] { new BulkGuidEntity(rolledBackId, "Rolled Back Bulk", 1) },
                autoSave: true
            );
            await uow.RollbackAsync();
        }

        Assert.Equal(0L, await ExecuteScalarAsync<long>(
            connectionString,
            $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{rolledBackId}'"
        ));

        var committedEntity = new BulkGuidEntity(Guid.Empty, "Committed Bulk", 2);
        using (var uow = unitOfWorkManager.Begin(
            new AbpUnitOfWorkOptions { IsTransactional = true }
        ))
        {
            var repository = app.ServiceProvider.GetRequiredService<
                IRepository<BulkGuidEntity, Guid>
            >();
            await repository.BulkInsertAsync(
                new[] { committedEntity },
                autoSave: true
            );
            await uow.CompleteAsync();
        }

        Assert.NotEqual(Guid.Empty, committedEntity.Id);
        Assert.Equal(1L, await ExecuteScalarAsync<long>(
            connectionString,
            $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{committedEntity.Id}'"
        ));
    }

    private static async Task TestBulkSaveChangesAsync(string connectionString)
    {
        var addedId = Guid.NewGuid();
        var addedIdentity = new BulkIdentityEntity("save");

        using (var context = CreateContext(connectionString))
        {
            context.GuidEntities.Add(new BulkGuidEntity(addedId, "Save Added", 7));
            context.IdentityEntities.Add(addedIdentity);
            var affected = await context.BulkSaveChangesAsync();
            Assert.Equal(2, affected);
            Assert.Equal(EntityState.Unchanged, context.Entry(context.GuidEntities.Local.Single()).State);
            Assert.Equal(EntityState.Unchanged, context.Entry(addedIdentity).State);
            Assert.False(context.ChangeTracker.HasChanges());
        }

        Assert.True(addedIdentity.Id > 0);
        Assert.Equal(4, addedIdentity.NameLength);
        Assert.Equal(1L, await ExecuteScalarAsync<long>(
            connectionString,
            $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{addedId}'"
        ));

        using (var context = CreateContext(connectionString))
        {
            var updated = new BulkGuidEntity(addedId, "Save Updated", 9);
            context.Entry(updated).State = EntityState.Modified;
            var affected = await context.BulkSaveChangesAsync();
            Assert.Equal(1, affected);
            Assert.Equal(EntityState.Unchanged, context.Entry(updated).State);
        }

        Assert.Equal(
            "Save Updated",
            await ExecuteScalarAsync<string>(
                connectionString,
                $"SELECT [Name] FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{addedId}'"
            )
        );

        using (var context = CreateContext(connectionString))
        {
            context.Entry(new BulkGuidEntity(addedId)).State = EntityState.Deleted;
            var affected = await context.BulkSaveChangesAsync();
            Assert.Equal(1, affected);
        }

        Assert.Equal(0L, await ExecuteScalarAsync<long>(
            connectionString,
            $"SELECT COUNT(*) FROM [dbo].[BulkGuidEntities] WHERE [Id] = '{addedId}'"
        ));
    }

    private static BulkSqlTestDbContext CreateContext(string connectionString)
    {
        var context = new BulkSqlTestDbContext(new SqlConnection(connectionString));
        context.Database.CommandTimeout = 120;
        return context;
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

    private static async Task CreateDatabaseAsync(string databaseName)
    {
        using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE [{databaseName}];";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DropDatabaseAsync(string databaseName)
    {
        try
        {
            using var connection = new SqlConnection(MasterConnectionString);
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText =
                $"IF DB_ID(N'{databaseName}') IS NOT NULL BEGIN " +
                $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{databaseName}]; END";
            await command.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best-effort cleanup of a temporary test database.
        }
    }

    private static async Task CreateTablesAsync(string connectionString)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE [dbo].[BulkGuidEntities] (
    [Id] uniqueidentifier NOT NULL PRIMARY KEY,
    [Name] nvarchar(128) NULL,
    [Count] int NULL,
    [ConcurrencyStamp] nvarchar(max) NULL
);
CREATE TABLE [dbo].[BulkIdentityEntities] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] nvarchar(128) NULL,
    [NameLength] AS (LEN([Name])) PERSISTED
);";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ExecuteScalarAsync<T>(string connectionString, string sql)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(value!, typeof(T));
    }

    private static string BuildConnectionString(string databaseName)
    {
        return
            $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true;Connect Timeout=60";
    }

    private sealed class TestDbContextProvider<TDbContext> : IDbContextProvider<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _context;

        public TestDbContextProvider(TDbContext context)
        {
            _context = context;
        }

        public Task<TDbContext> GetDbContextAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_context);
        }
    }
}
