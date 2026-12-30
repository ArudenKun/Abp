using System;
using System.Data.Common;
using System.Data.Entity;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework6.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework6.Tests;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpEntityFramework6Module)
)]
public class AbpEntityFramework6TestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TestEf6DbContext>(options =>
        {
            options.AddDefaultRepositories();
        });
    }
}

public class TestEf6DbContext : AbpDbContext<TestEf6DbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public TestEf6DbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }
}

public class Book : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }

    public string Title { get; set; } = string.Empty;

    protected Book()
    {
    }

    public Book(Guid id, string title, Guid? tenantId = null)
        : base(id)
    {
        Title = title;
        TenantId = tenantId;
    }
}

public class EntityFramework6Tests
{
    [Fact]
    public async Task Repository_Should_Insert_SoftDelete_And_Filter_By_Tenant()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var app = AbpApplicationFactory.Create<AbpEntityFramework6TestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
        });
        app.Initialize();

        var uowManager = app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        var currentTenant = app.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var dataFilter = app.ServiceProvider.GetRequiredService<IDataFilter>();

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var bookId = Guid.NewGuid();

        // Insert in Tenant A
        using (currentTenant.Change(tenantA))
        using (var uow = uowManager.Begin())
        {
            var repo = app.ServiceProvider.GetRequiredService<IRepository<Book, Guid>>();
            await repo.InsertAsync(new Book(bookId, "Clean Architecture"), autoSave: true);
            await uow.CompleteAsync();
        }

        // Verify Tenant B cannot see Tenant A's book
        using (currentTenant.Change(tenantB))
        using (var uow = uowManager.Begin())
        {
            var repo = app.ServiceProvider.GetRequiredService<IRepository<Book, Guid>>();
            Assert.Empty(await repo.GetListAsync());
            await uow.CompleteAsync();
        }

        // Soft delete in Tenant A and verify ISoftDelete filter hides it unless disabled
        using (currentTenant.Change(tenantA))
        using (var uow = uowManager.Begin())
        {
            var repo = app.ServiceProvider.GetRequiredService<IRepository<Book, Guid>>();
            var book = await repo.GetAsync(bookId);
            Assert.NotEqual(default, book.CreationTime);

            await repo.DeleteAsync(book, autoSave: true);
            Assert.Null(await repo.FindAsync(bookId));

            using (dataFilter.Disable<ISoftDelete>())
            {
                var deletedBook = await repo.FindAsync(bookId);
                Assert.NotNull(deletedBook);
                Assert.True(deletedBook!.IsDeleted);
                Assert.NotNull(deletedBook.DeletionTime);
            }

            await uow.CompleteAsync();
        }
    }

    [Fact]
    public async Task UnitOfWork_Rollback_Should_Not_Persist_Changes()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var app = AbpApplicationFactory.Create<AbpEntityFramework6TestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
        });
        app.Initialize();

        var uowManager = app.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        using (var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true }))
        {
            var repo = app.ServiceProvider.GetRequiredService<IRepository<Book, Guid>>();
            await repo.InsertAsync(new Book(Guid.NewGuid(), "Rolled Back"), autoSave: true);
            await uow.RollbackAsync();
        }

        using (var uow = uowManager.Begin())
        {
            var repo = app.ServiceProvider.GetRequiredService<IRepository<Book, Guid>>();
            Assert.Empty(await repo.GetListAsync());
            await uow.CompleteAsync();
        }
    }
}
