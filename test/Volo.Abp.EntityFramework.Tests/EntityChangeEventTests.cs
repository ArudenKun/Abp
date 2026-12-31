using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

public class EntityChangeEventTests
{
    [Fact]
    public async Task Created_Updated_Deleted_And_Changed_Events_Should_Be_Published_After_Commit()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var app = AbpApplicationFactory.Create<AbpEntityFrameworkTestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
        });
        app.Initialize();

        var services = app.ServiceProvider;
        var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
        var eventBus = services.GetRequiredService<ILocalEventBus>();
        var events = new List<string>();

        using var changedSubscription = eventBus.Subscribe<EntityChangedEventData<Book>>(data =>
        {
            lock (events) events.Add("changed:" + data.Entity.Title);
            return Task.CompletedTask;
        });
        using var createdSubscription = eventBus.Subscribe<EntityCreatedEventData<Book>>(data =>
        {
            lock (events) events.Add("created:" + data.Entity.Title);
            return Task.CompletedTask;
        });
        using var updatedSubscription = eventBus.Subscribe<EntityUpdatedEventData<Book>>(data =>
        {
            lock (events) events.Add("updated:" + data.Entity.Title);
            return Task.CompletedTask;
        });
        using var deletedSubscription = eventBus.Subscribe<EntityDeletedEventData<Book>>(data =>
        {
            lock (events) events.Add("deleted:" + data.Entity.Title);
            return Task.CompletedTask;
        });

        var bookId = Guid.NewGuid();
        using (var uow = uowManager.Begin())
        {
            var repo = services.GetRequiredService<IRepository<Book, Guid>>();
            await repo.InsertAsync(new Book(bookId, "Entity Events"), autoSave: true);
            Assert.Empty(events);
            await uow.CompleteAsync();
        }

        Assert.Contains("created:Entity Events", events);
        Assert.Contains("changed:Entity Events", events);

        events.Clear();
        using (var uow = uowManager.Begin())
        {
            var repo = services.GetRequiredService<IRepository<Book, Guid>>();
            var book = await repo.GetAsync(bookId);
            book.Title = "Entity Events Updated";
            await repo.UpdateAsync(book, autoSave: true);
            Assert.Empty(events);
            await uow.CompleteAsync();
        }

        Assert.Contains("updated:Entity Events Updated", events);
        Assert.Contains("changed:Entity Events Updated", events);

        events.Clear();
        using (var uow = uowManager.Begin())
        {
            var repo = services.GetRequiredService<IRepository<Book, Guid>>();
            var book = await repo.GetAsync(bookId);
            await repo.DeleteAsync(book, autoSave: true);
            Assert.Empty(events);
            await uow.CompleteAsync();
        }

        Assert.Contains("deleted:Entity Events Updated", events);
        Assert.Contains("changed:Entity Events Updated", events);
    }

    [Fact]
    public async Task Events_Should_Not_Be_Published_When_UnitOfWork_Is_Not_Completed()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        using var app = AbpApplicationFactory.Create<AbpEntityFrameworkTestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
        });
        app.Initialize();

        var services = app.ServiceProvider;
        var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
        var eventBus = services.GetRequiredService<ILocalEventBus>();
        var events = new List<string>();
        using var subscription = eventBus.Subscribe<EntityChangedEventData<Book>>(data =>
        {
            lock (events) events.Add(data.Entity.Title);
            return Task.CompletedTask;
        });

        using (var uow = uowManager.Begin())
        {
            var repo = services.GetRequiredService<IRepository<Book, Guid>>();
            await repo.InsertAsync(new Book(Guid.NewGuid(), "Rolled Back"), autoSave: true);
        }

        Assert.Empty(events);
    }
}
