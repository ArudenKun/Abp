using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;
using AuditLogEntity = Volo.Abp.AuditLogging.AuditLog;

namespace Volo.Abp.AspNet.AuditLogging.Tests;

public class AuditingStoreTests
{
    [Fact]
    public async Task SaveAsync_Should_Persist_Complete_Audit_Log_And_Redact_Sensitive_Parameters()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var executionTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var tenantId = Guid.NewGuid();
        var tenantName = "acme";
        var userId = Guid.NewGuid();
        var impersonatorUserId = Guid.NewGuid();
        var impersonatorTenantId = Guid.NewGuid();
        var entityId = Guid.NewGuid();
        var actionParameters =
            "{\"userName\":\"alice\", \"password\" : \"p@ss\",\"clientSecret\":\"shh\"," +
            "\"access_token\":\"tok-123-xyz\",\"verificationCode\":\"123456\",\"other\":\"kept\"}";

        var auditInfo = new AuditLogInfo
        {
            ApplicationName = "TestApp",
            TenantId = tenantId,
            TenantName = tenantName,
            UserId = userId,
            UserName = "alice",
            ImpersonatorUserId = impersonatorUserId,
            ImpersonatorUserName = "admin",
            ImpersonatorTenantId = impersonatorTenantId,
            ImpersonatorTenantName = "admin-tenant",
            ExecutionTime = executionTime,
            ExecutionDuration = 321,
            ClientId = "client-42",
            CorrelationId = "corr-123",
            ClientIpAddress = "203.0.113.10",
            ClientName = "TestClient",
            BrowserInfo = "TestBrowser",
            HttpMethod = "POST",
            HttpStatusCode = 201,
            Url = "https://localhost/api/books?x=1",
            Comments = new List<string> { "first comment", "second comment" },
            Actions = new List<AuditLogActionInfo>
            {
                new AuditLogActionInfo
                {
                    ServiceName = "BooksAppService",
                    MethodName = "CreateAsync",
                    Parameters = actionParameters,
                    ExecutionTime = executionTime.AddMilliseconds(10),
                    ExecutionDuration = 45
                },
                new AuditLogActionInfo
                {
                    ServiceName = "BooksAppService",
                    MethodName = "NotifyAsync",
                    Parameters = null!,
                    ExecutionTime = executionTime.AddMilliseconds(20),
                    ExecutionDuration = 5
                }
            }
        };
        auditInfo.ExtraProperties["custom"] = "value";
        auditInfo.Actions[0].ExtraProperties["client"] = "web";
        auditInfo.Actions[1].ExtraProperties["flag"] = true;
        auditInfo.Exceptions.Add(new InvalidOperationException("first failure"));
        auditInfo.Exceptions.Add(new InvalidOperationException("second failure"));

        var entityChange = new EntityChangeInfo
        {
            ChangeTime = executionTime.AddMilliseconds(30),
            ChangeType = EntityChangeType.Updated,
            EntityId = entityId.ToString(),
            EntityTypeFullName = "TestApp.Book",
            EntityTenantId = tenantId,
            PropertyChanges = new List<EntityPropertyChangeInfo>
            {
                new EntityPropertyChangeInfo
                {
                    PropertyName = "Title",
                    PropertyTypeFullName = "System.String",
                    OriginalValue = "Old title",
                    NewValue = "New title"
                }
            }
        };
        entityChange.ExtraProperties["source"] = "ef";
        auditInfo.EntityChanges.Add(entityChange);

        await AuditLoggingTestHelper.SaveAuditAsync(app, auditInfo);

        var logs = await LoadLogsAsync(app);
        var log = Assert.Single(logs);

        Assert.NotEqual(Guid.Empty, log.Id);
        Assert.Equal("TestApp", log.ApplicationName);
        Assert.Equal(tenantId, log.TenantId);
        Assert.Equal(tenantName, log.TenantName);
        Assert.Equal(userId, log.UserId);
        Assert.Equal("alice", log.UserName);
        Assert.Equal(impersonatorUserId, log.ImpersonatorUserId);
        Assert.Equal("admin", log.ImpersonatorUserName);
        Assert.Equal(impersonatorTenantId, log.ImpersonatorTenantId);
        Assert.Equal("admin-tenant", log.ImpersonatorTenantName);
        Assert.Equal(executionTime, log.ExecutionTime);
        Assert.Equal(321, log.ExecutionDuration);
        Assert.Equal("client-42", log.ClientId);
        Assert.Equal("corr-123", log.CorrelationId);
        Assert.Equal("203.0.113.10", log.ClientIpAddress);
        Assert.Equal("TestClient", log.ClientName);
        Assert.Equal("TestBrowser", log.BrowserInfo);
        Assert.Equal("POST", log.HttpMethod);
        Assert.Equal(201, log.HttpStatusCode);
        Assert.Equal("https://localhost/api/books?x=1", log.Url);

        Assert.Contains("first failure", log.Exceptions);
        Assert.Contains("second failure", log.Exceptions);
        Assert.Contains(Environment.NewLine, log.Exceptions);
        Assert.Equal("first comment" + Environment.NewLine + "second comment", log.Comments);

        Assert.Equal(2, log.Actions.Count);
        var createAction = Assert.Single(log.Actions, action => action.MethodName == "CreateAsync");
        Assert.Equal("BooksAppService", createAction.ServiceName);
        Assert.Equal(executionTime.AddMilliseconds(10), createAction.ExecutionTime);
        Assert.Equal(45, createAction.ExecutionDuration);
        Assert.Equal(log.Id, createAction.AuditLogId);
        Assert.Equal(tenantId, createAction.TenantId);
        Assert.Contains("\"userName\":\"alice\"", createAction.Parameters);
        Assert.Contains("\"password\" : \"***\"", createAction.Parameters);
        Assert.Contains("\"clientSecret\":\"***\"", createAction.Parameters);
        Assert.Contains("\"access_token\":\"***\"", createAction.Parameters);
        Assert.Contains("\"verificationCode\":\"***\"", createAction.Parameters);
        Assert.Contains("\"other\":\"kept\"", createAction.Parameters);
        Assert.DoesNotContain("p@ss", createAction.Parameters);
        Assert.DoesNotContain("shh", createAction.Parameters);
        Assert.DoesNotContain("tok-123-xyz", createAction.Parameters);
        Assert.DoesNotContain("123456", createAction.Parameters);

        var notifyAction = Assert.Single(log.Actions, action => action.MethodName == "NotifyAsync");
        Assert.Equal(string.Empty, notifyAction.Parameters);

        var storedEntityChange = Assert.Single(log.EntityChanges);
        Assert.Equal(log.Id, storedEntityChange.AuditLogId);
        Assert.Equal(tenantId, storedEntityChange.TenantId);
        Assert.Equal(executionTime.AddMilliseconds(30), storedEntityChange.ChangeTime);
        Assert.Equal(EntityChangeType.Updated, storedEntityChange.ChangeType);
        Assert.Equal(entityId.ToString(), storedEntityChange.EntityId);
        Assert.Equal("TestApp.Book", storedEntityChange.EntityTypeFullName);
        Assert.Equal(tenantId, storedEntityChange.EntityTenantId);

        var propertyChange = Assert.Single(storedEntityChange.PropertyChanges);
        Assert.Equal(storedEntityChange.Id, propertyChange.EntityChangeId);
        Assert.Equal(tenantId, propertyChange.TenantId);
        Assert.Equal("Title", propertyChange.PropertyName);
        Assert.Equal("System.String", propertyChange.PropertyTypeFullName);
        Assert.Equal("Old title", propertyChange.OriginalValue);
        Assert.Equal("New title", propertyChange.NewValue);
    }

    [Fact]
    public async Task SaveAsync_Should_Use_Default_Values_For_Empty_Audit_Info()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var auditInfo = new AuditLogInfo
        {
            Actions = null!
        };
        auditInfo.Exceptions.Clear();
        auditInfo.Comments.Clear();

        await AuditLoggingTestHelper.SaveAuditAsync(app, auditInfo);

        var log = Assert.Single(await LoadLogsAsync(app));
        Assert.Equal(string.Empty, log.ApplicationName);
        Assert.Null(log.TenantId);
        Assert.Equal(string.Empty, log.TenantName);
        Assert.Null(log.UserId);
        Assert.Equal(string.Empty, log.UserName);
        Assert.Equal(string.Empty, log.ClientIpAddress);
        Assert.Equal(string.Empty, log.ClientName);
        Assert.Equal(string.Empty, log.ClientId);
        Assert.Equal(string.Empty, log.CorrelationId);
        Assert.Equal(string.Empty, log.BrowserInfo);
        Assert.Equal(string.Empty, log.HttpMethod);
        Assert.Equal(string.Empty, log.Url);
        Assert.Null(log.HttpStatusCode);
        Assert.Equal(string.Empty, log.ImpersonatorUserName);
        Assert.Equal(string.Empty, log.ImpersonatorTenantName);
        Assert.Equal(string.Empty, log.Exceptions);
        Assert.Equal(string.Empty, log.Comments);
        Assert.Empty(log.Actions);
        Assert.Empty(log.EntityChanges);
        Assert.Empty(log.ExtraProperties);
    }

    [Fact]
    public async Task SaveAsync_Should_Throw_For_Null_Audit_Info()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        using var scope = app.ServiceProvider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IAuditingStore>();

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.SaveAsync(null!));
    }

    [Fact]
    public async Task SaveAsync_Should_Commit_In_A_Dedicated_Unit_Of_Work()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        using (var scope = app.ServiceProvider.CreateScope())
        {
            var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
            using var ambientUow = uowManager.Begin(
                new AbpUnitOfWorkOptions { IsTransactional = true }
            );
            await AuditLoggingTestHelper.SaveAuditAsync(
                app,
                new AuditLogInfo
                {
                    ApplicationName = "DedicatedUow",
                    HttpMethod = "POST",
                    Url = "https://localhost/api/dedicated"
                }
            );

            // Disposing the ambient unit of work without CompleteAsync rolls it back.
        }

        var log = Assert.Single(await LoadLogsAsync(app));
        Assert.Equal("DedicatedUow", log.ApplicationName);
        Assert.Equal("https://localhost/api/dedicated", log.Url);
    }

    private static Task<List<AuditLogEntity>> LoadLogsAsync(
        IAbpApplicationWithInternalServiceProvider app
    )
    {
        return AuditLoggingTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            using var filter = services.GetRequiredService<IDataFilter>().Disable<IMultiTenant>();
            var repository = services.GetRequiredService<IRepository<AuditLogEntity, Guid>>();
            var query = (await repository.GetQueryableAsync())
                .Include(log => log.Actions)
                .Include(log => log.EntityChanges.Select(change => change.PropertyChanges));

            return await query.ToListAsync();
        });
    }
}
