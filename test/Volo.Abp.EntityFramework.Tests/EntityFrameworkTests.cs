using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Threading.Tasks;
using EntityFramework.DynamicFilters;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework.DataFilters;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Json.Newtonsoft;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpEntityFrameworkModule),
    typeof(AbpJsonNewtonsoftModule)
)]
public class AbpEntityFrameworkTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TestEfDbContext>(options =>
        {
            options.AddDefaultRepositories();
        });

        context.Services.AddEntityCache<Book, Guid>();
        context.Services.AddEntityCache<Book, BookCacheItem, Guid>();
        context.Services.AddTransient<IObjectMapper<Book, BookCacheItem>, BookCacheItemMapper>();
    }
}

public class TestEfDbContext : AbpDbContext<TestEfDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public DbSet<BookChapter> BookChapters { get; set; } = null!;

    public int CurrentCategoryId { get; set; }

    public TestEfDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false) { }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddAbpDataFilter<IIsActive>("IsActive", (IIsActive entity) => entity.IsActive);

        modelBuilder.AddAbpDataFilter<IHasCategory, TestEfDbContext, int>(
            "Category",
            (IHasCategory entity, int categoryId) => entity.CategoryId == categoryId,
            context => context.CurrentCategoryId
        );
    }
}

public interface IIsActive
{
    bool IsActive { get; set; }
}

public interface IHasCategory
{
    int CategoryId { get; set; }
}

public class Book : FullAuditedAggregateRoot<Guid>, IMultiTenant, IIsActive, IHasCategory
{
    private string? _extraPropertiesJson;

    public string? ExtraPropertiesJson
    {
        get => _extraPropertiesJson;
        set
        {
            if (string.Equals(_extraPropertiesJson, value, StringComparison.Ordinal))
            {
                return;
            }

            _extraPropertiesJson = value;
            this.LoadExtraPropertiesFromJson(value);
        }
    }

    public Guid? TenantId { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int CategoryId { get; set; }

    public virtual ICollection<BookChapter> Chapters { get; set; } = new List<BookChapter>();

    protected Book() { }

    public Book(
        Guid id,
        string title,
        Guid? tenantId = null,
        bool isActive = true,
        int categoryId = 0
    )
        : base(id)
    {
        Title = title;
        TenantId = tenantId;
        IsActive = isActive;
        CategoryId = categoryId;
    }
}

public class BookCacheItem
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public bool IsActive { get; set; }
}

public class BookCacheItemMapper : IObjectMapper<Book, BookCacheItem>
{
    public BookCacheItem Map(Book source)
    {
        return new BookCacheItem
        {
            Id = source.Id,
            Title = source.Title,
            TenantId = source.TenantId,
            IsActive = source.IsActive,
        };
    }

    public BookCacheItem Map(Book source, BookCacheItem destination)
    {
        destination.Id = source.Id;
        destination.Title = source.Title;
        destination.TenantId = source.TenantId;
        destination.IsActive = source.IsActive;
        return destination;
    }
}

public class BookChapter : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }

    public Guid BookId { get; set; }

    public virtual Book Book { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    protected BookChapter() { }

    public BookChapter(Guid id, Guid bookId, string title, Guid? tenantId = null)
        : base(id)
    {
        BookId = bookId;
        Title = title;
        TenantId = tenantId;
    }
}

public class EntityFrameworkTests
{
    [Fact]
    public async Task Repository_Should_Insert_SoftDelete_And_Filter_By_Tenant()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var dataFilter = services.GetRequiredService<IDataFilter>();

                var tenantA = Guid.NewGuid();
                var tenantB = Guid.NewGuid();
                var bookId = Guid.NewGuid();

                // Insert in Tenant A
                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(new Book(bookId, "Clean Architecture"), autoSave: true);
                    await uow.CompleteAsync();
                }

                // Verify Tenant B cannot see Tenant A's book
                using (currentTenant.Change(tenantB))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    Assert.Empty(await repo.GetListAsync());
                    await uow.CompleteAsync();
                }

                // Soft delete in Tenant A and verify ISoftDelete filter hides it unless disabled
                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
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
        );
    }

    [Fact]
    public async Task UnitOfWork_Rollback_Should_Not_Persist_Changes()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();

                using (
                    var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true })
                )
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(new Book(Guid.NewGuid(), "Rolled Back"), autoSave: true);
                    await uow.RollbackAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    Assert.Empty(await repo.GetListAsync());
                    await uow.CompleteAsync();
                }
            }
        );
    }

    [Fact]
    public async Task Filters_Should_Apply_To_Direct_DbSet_Queries_And_Includes()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var dataFilter = services.GetRequiredService<IDataFilter>();
                var tenantA = Guid.NewGuid();
                var bookId = Guid.NewGuid();
                var chapterId = Guid.NewGuid();

                using (currentTenant.Change(tenantA))
                {
                    using (var uow = uowManager.Begin())
                    {
                        var bookRepo = services.GetRequiredService<IRepository<Book, Guid>>();
                        var chapterRepo = services.GetRequiredService<
                            IRepository<BookChapter, Guid>
                        >();

                        await bookRepo.InsertAsync(
                            new Book(bookId, "Domain-Driven Design", tenantA),
                            autoSave: true
                        );
                        await chapterRepo.InsertAsync(
                            new BookChapter(chapterId, bookId, "Entities", tenantA),
                            autoSave: true
                        );
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var dbContext = await services
                            .GetRequiredService<IDbContextProvider<TestEfDbContext>>()
                            .GetDbContextAsync();

                        var book = await dbContext
                            .Set<Book>()
                            .Include(x => x.Chapters)
                            .SingleAsync(x => x.Id == bookId);

                        Assert.Single(book.Chapters);
                        Assert.Equal(chapterId, book.Chapters.Single().Id);
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var chapterRepo = services.GetRequiredService<
                            IRepository<BookChapter, Guid>
                        >();
                        await chapterRepo.DeleteAsync(chapterId, autoSave: true);
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var dbContext = await services
                            .GetRequiredService<IDbContextProvider<TestEfDbContext>>()
                            .GetDbContextAsync();

                        var book = await dbContext
                            .Set<Book>()
                            .Include(x => x.Chapters)
                            .SingleAsync(x => x.Id == bookId);
                        Assert.Empty(book.Chapters);

                        using (dataFilter.Disable<ISoftDelete>())
                        {
                            var bookWithDeletedChapter = await dbContext
                                .Set<Book>()
                                .Include(x => x.Chapters)
                                .SingleAsync(x => x.Id == bookId);
                            Assert.Single(bookWithDeletedChapter.Chapters);
                            Assert.Equal(chapterId, bookWithDeletedChapter.Chapters.Single().Id);
                        }

                        await uow.CompleteAsync();
                    }
                }
            }
        );
    }

    [Fact]
    public async Task MultiTenant_Filter_Should_Isolate_Host_And_Tenants()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var dataFilter = services.GetRequiredService<IDataFilter>();
                var hostBookId = Guid.NewGuid();
                var tenantBookId = Guid.NewGuid();
                var tenantA = Guid.NewGuid();

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(new Book(hostBookId, "Host Book"), autoSave: true);
                    await uow.CompleteAsync();
                }

                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(
                        new Book(tenantBookId, "Tenant Book", tenantA),
                        autoSave: true
                    );
                    await uow.CompleteAsync();
                }

                using (currentTenant.Change(null))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    var books = await repo.GetListAsync();
                    Assert.Single(books);
                    Assert.Equal(hostBookId, books.Single().Id);

                    using (dataFilter.Disable<IMultiTenant>())
                    {
                        var allBooks = await repo.GetListAsync();
                        Assert.Equal(2, allBooks.Count);
                        Assert.Contains(allBooks, x => x.Id == hostBookId);
                        Assert.Contains(allBooks, x => x.Id == tenantBookId);
                    }

                    await uow.CompleteAsync();
                }
            }
        );
    }

    [Fact]
    public async Task Custom_DataFilters_Should_Apply_And_Respect_IDataFilter()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var dataFilter = services.GetRequiredService<IDataFilter>();
                var tenantA = Guid.NewGuid();
                var activeId = Guid.NewGuid();
                var inactiveId = Guid.NewGuid();
                var category7Id = Guid.NewGuid();
                var category8Id = Guid.NewGuid();

                using (currentTenant.Change(tenantA))
                {
                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        await repo.InsertAsync(
                            new Book(activeId, "Active", tenantA),
                            autoSave: true
                        );
                        await repo.InsertAsync(
                            new Book(inactiveId, "Inactive", tenantA, isActive: false),
                            autoSave: true
                        );
                        await repo.InsertAsync(
                            new Book(category7Id, "Category 7", tenantA, categoryId: 7),
                            autoSave: true
                        );
                        await repo.InsertAsync(
                            new Book(category8Id, "Category 8", tenantA, categoryId: 8),
                            autoSave: true
                        );
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        var activeBooks = await repo.GetListAsync();
                        Assert.Contains(activeBooks, x => x.Id == activeId);
                        Assert.DoesNotContain(activeBooks, x => x.Id == inactiveId);

                        using (dataFilter.Disable<IIsActive>())
                        {
                            var allActiveStates = await repo.GetListAsync();
                            Assert.Contains(allActiveStates, x => x.Id == activeId);
                            Assert.Contains(allActiveStates, x => x.Id == inactiveId);
                        }

                        var activeBooksAgain = await repo.GetListAsync();
                        Assert.DoesNotContain(activeBooksAgain, x => x.Id == inactiveId);
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var dbContext = await services
                            .GetRequiredService<IDbContextProvider<TestEfDbContext>>()
                            .GetDbContextAsync();

                        dbContext.CurrentCategoryId = 7;
                        var category7Books = await dbContext.Set<Book>().ToListAsync();
                        Assert.Single(category7Books);
                        Assert.Equal(category7Id, category7Books.Single().Id);

                        dbContext.CurrentCategoryId = 8;
                        var category8Books = await dbContext.Set<Book>().ToListAsync();
                        Assert.Single(category8Books);
                        Assert.Equal(category8Id, category8Books.Single().Id);

                        using (dataFilter.Disable<IHasCategory>())
                        {
                            dbContext.CurrentCategoryId = 7;
                            var allCategories = await dbContext.Set<Book>().ToListAsync();
                            Assert.Contains(allCategories, x => x.Id == category7Id);
                            Assert.Contains(allCategories, x => x.Id == category8Id);
                        }

                        await uow.CompleteAsync();
                    }
                }
            }
        );
    }

    [Fact]
    public async Task Store_Model_Should_Not_Include_DynamicFilter_Annotations()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();

                using (var uow = uowManager.Begin())
                {
                    var dbContext = await services
                        .GetRequiredService<IDbContextProvider<TestEfDbContext>>()
                        .GetDbContextAsync();

                    var objectContext = ((IObjectContextAdapter)dbContext).ObjectContext;
                    var storeEntityTypes = objectContext
                        .MetadataWorkspace.GetItems<EntityType>(DataSpace.SSpace)
                        .ToList();

                    Assert.NotEmpty(storeEntityTypes);
                    Assert.DoesNotContain(
                        storeEntityTypes.SelectMany(x => x.MetadataProperties),
                        x => x.Name.Contains("DynamicFilter_")
                    );

                    await uow.CompleteAsync();
                }
            }
        );
    }

    [Fact]
    public async Task EntityCache_Should_Cache_Dto_And_Invalidate_On_Update_And_Delete()
    {
        await RunWithAppAsync(
            async (services, connection) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var cache = services.GetRequiredService<IEntityCache<BookCacheItem, Guid>>();
                var tenantA = Guid.NewGuid();
                var bookId = Guid.NewGuid();

                using (currentTenant.Change(tenantA))
                {
                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        await repo.InsertAsync(
                            new Book(bookId, "Original", tenantA),
                            autoSave: true
                        );
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var item = await cache.GetAsync(bookId);
                        Assert.Equal(bookId, item.Id);
                        Assert.Equal("Original", item.Title);
                        await uow.CompleteAsync();
                    }

                    // Change the row behind the caching layer without publishing ABP entity change events.
                    using (var sideContext = new TestEfDbContext(connection))
                    {
                        sideContext.DisableFilter(AbpDataFilterNames.MultiTenant);
                        var sideBook = sideContext.Set<Book>().Single(x => x.Id == bookId);
                        sideBook.Title = "Changed Directly";
                        sideContext.SaveChanges();
                    }

                    // The cached DTO is still served.
                    using (var uow = uowManager.Begin())
                    {
                        var cached = await cache.FindAsync(bookId);
                        Assert.NotNull(cached);
                        Assert.Equal("Original", cached!.Title);
                        await uow.CompleteAsync();
                    }

                    // Saving through the ABP repository invalidates the cached entry.
                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        var book = await repo.GetAsync(bookId);
                        book.Title = "Updated Through Repository";
                        await repo.UpdateAsync(book, autoSave: true);
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var refreshed = await cache.GetAsync(bookId);
                        Assert.Equal("Updated Through Repository", refreshed.Title);
                        await uow.CompleteAsync();
                    }

                    var entityCache = services.GetRequiredService<IEntityCache<Book, Guid>>();

                    using (var uow = uowManager.Begin())
                    {
                        Assert.Equal(
                            "Updated Through Repository",
                            (await entityCache.GetAsync(bookId)).Title
                        );
                        await uow.CompleteAsync();
                    }

                    // Soft delete also invalidates the cached entries.
                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        await repo.DeleteAsync(bookId, autoSave: true);
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        Assert.Null(await cache.FindAsync(bookId));
                        Assert.Null(await entityCache.FindAsync(bookId));
                        await uow.CompleteAsync();
                    }
                }
            }
        );
    }

    [Fact]
    public async Task EntityCache_Should_Support_Batch_Methods_And_Direct_Entity_Items()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var dtoCache = services.GetRequiredService<IEntityCache<BookCacheItem, Guid>>();
                var entityCache = services.GetRequiredService<IEntityCache<Book, Guid>>();
                var tenantA = Guid.NewGuid();
                var book1Id = Guid.NewGuid();
                var book2Id = Guid.NewGuid();
                var missingId = Guid.NewGuid();

                using (currentTenant.Change(tenantA))
                {
                    using (var uow = uowManager.Begin())
                    {
                        var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                        await repo.InsertAsync(
                            new Book(book1Id, "Book 1", tenantA),
                            autoSave: true
                        );
                        await repo.InsertAsync(
                            new Book(book2Id, "Book 2", tenantA),
                            autoSave: true
                        );
                        await uow.CompleteAsync();
                    }

                    using (var uow = uowManager.Begin())
                    {
                        var items = await dtoCache.GetManyAsync(new[] { book1Id, book2Id });
                        Assert.Equal(2, items.Count);
                        Assert.Equal("Book 1", items[0].Title);
                        Assert.Equal("Book 2", items[1].Title);

                        var dictionary = await dtoCache.GetManyAsDictionaryAsync(
                            new[] { book1Id, book2Id }
                        );
                        Assert.Equal("Book 1", dictionary[book1Id].Title);
                        Assert.Equal("Book 2", dictionary[book2Id].Title);

                        var foundMany = await dtoCache.FindManyAsync(new[] { book1Id, missingId });
                        Assert.NotNull(foundMany[0]);
                        Assert.Null(foundMany[1]);
                        var dictionaryWithMissing = await dtoCache.FindManyAsDictionaryAsync(
                            new[] { book1Id, missingId }
                        );
                        Assert.False(
                            dictionaryWithMissing.TryGetValue(missingId, out var missingItem)
                                && missingItem != null
                        );

                        var entity = await entityCache.GetAsync(book1Id);
                        Assert.Equal(book1Id, entity.Id);
                        Assert.Equal("Book 1", entity.Title);
                        await uow.CompleteAsync();
                    }
                }
            }
        );
    }

    [Fact]
    public async Task EntityCache_Should_Isolate_MultiTenant_Items()
    {
        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var currentTenant = services.GetRequiredService<ICurrentTenant>();
                var cache = services.GetRequiredService<IEntityCache<BookCacheItem, Guid>>();
                var tenantA = Guid.NewGuid();
                var tenantB = Guid.NewGuid();
                var bookId = Guid.NewGuid();

                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(
                        new Book(bookId, "Tenant A Book", tenantA),
                        autoSave: true
                    );
                    await uow.CompleteAsync();
                }

                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    Assert.Equal("Tenant A Book", (await cache.GetAsync(bookId)).Title);
                    await uow.CompleteAsync();
                }

                using (currentTenant.Change(tenantB))
                using (var uow = uowManager.Begin())
                {
                    Assert.Null(await cache.FindAsync(bookId));
                    await uow.CompleteAsync();
                }

                using (currentTenant.Change(tenantA))
                using (var uow = uowManager.Begin())
                {
                    Assert.Equal("Tenant A Book", (await cache.GetAsync(bookId)).Title);
                    await uow.CompleteAsync();
                }
            }
        );
    }

    [Fact]
    public async Task ExtraProperties_Should_Persist_RoundTrip_Through_Json_Column()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<Book, int>("Rank");

        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var bookId = Guid.NewGuid();

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    var book = new Book(bookId, "Extensible Book");
                    book.ExtraProperties["Rank"] = 7;
                    book.ExtraProperties["Note"] = "First edition";
                    await repo.InsertAsync(book, autoSave: true);
                    await uow.CompleteAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    var book = await repo.GetAsync(bookId);
                    Assert.Equal(7, book.GetProperty<int>("Rank"));
                    Assert.Equal("First edition", book.GetProperty<string>("Note"));
                    Assert.False(string.IsNullOrWhiteSpace(book.ExtraPropertiesJson));
                    Assert.Contains("\"Note\":\"First edition\"", book.ExtraPropertiesJson);

                    book.ExtraProperties["Note"] = "Second edition";
                    await repo.UpdateAsync(book, autoSave: true);
                    await uow.CompleteAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    var book = await repo.GetAsync(bookId);
                    Assert.Equal("Second edition", book.GetProperty<string>("Note"));
                    await uow.CompleteAsync();
                }
            }
        );
    }

    [Fact]
    public async Task ExtraProperties_Only_Update_Should_Invalidate_Entity_Cache()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<Book, string>("Note");

        await RunWithAppAsync(
            async (services, _) =>
            {
                var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
                var cache = services.GetRequiredService<IEntityCache<Book, Guid>>();
                var bookId = Guid.NewGuid();

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    await repo.InsertAsync(new Book(bookId, "Cached Extensible Book"), autoSave: true);
                    await uow.CompleteAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var cached = await cache.GetAsync(bookId);
                    Assert.NotNull(cached);
                    await uow.CompleteAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var repo = services.GetRequiredService<IRepository<Book, Guid>>();
                    var book = await repo.GetAsync(bookId);
                    book.ExtraProperties["Note"] = "Updated note only";
                    await repo.UpdateAsync(book, autoSave: true);
                    await uow.CompleteAsync();
                }

                using (var uow = uowManager.Begin())
                {
                    var cached = await cache.GetAsync(bookId);
                    Assert.Equal("Updated note only", cached.GetProperty<string>("Note"));
                    await uow.CompleteAsync();
                }
            }
        );
    }

    private static async Task RunWithAppAsync(Func<IServiceProvider, DbConnection, Task> testAction)
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var app = AbpApplicationFactory.Create<AbpEntityFrameworkTestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
        });
        app.Initialize();

        await testAction(app.ServiceProvider, connection);
    }
}
