using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

public class AuditEntityChangeTests
{
    private sealed class RecordingAuditingStore : IAuditingStore
    {
        public List<AuditLogInfo> Logs { get; } = new List<AuditLogInfo>();

        public Task SaveAsync(AuditLogInfo auditInfo)
        {
            Logs.Add(auditInfo);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SaveChanges_Should_Collect_Entity_Changes_For_Audit_Log()
    {
        using var connection = Effort.DbConnectionFactory.CreateTransient();
        var store = new RecordingAuditingStore();
        using var app = AbpApplicationFactory.Create<AbpEntityFrameworkTestModule>(options =>
        {
            options.UseAutofac();
            options.Services.AddSingleton<DbConnection>(connection);
            options.Services.AddSingleton<IAuditingStore>(store);
        });
        app.Initialize();

        var services = app.ServiceProvider;
        var auditingManager = services.GetRequiredService<IAuditingManager>();
        var uowManager = services.GetRequiredService<IUnitOfWorkManager>();
        var bookId = Guid.NewGuid();

        using (var saveHandle = auditingManager.BeginScope())
        {
            using (var uow = uowManager.Begin())
            {
                var repository = services.GetRequiredService<IRepository<Book, Guid>>();
                await repository.InsertAsync(new Book(bookId, "Audited Book"), autoSave: true);
                await uow.CompleteAsync();
            }

            await saveHandle.SaveAsync();
        }

        var log = Assert.Single(store.Logs);
        var change = Assert.Single(log.EntityChanges);
        Assert.Equal(EntityChangeType.Created, change.ChangeType);
        Assert.Equal(bookId.ToString(), change.EntityId);
        Assert.Contains(
            change.PropertyChanges,
            property => property.PropertyName == "Title" && property.NewValue == "Audited Book"
        );
    }
}
