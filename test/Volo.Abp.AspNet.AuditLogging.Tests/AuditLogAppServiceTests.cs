using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace Volo.Abp.AspNet.AuditLogging.Tests;

public class AuditLogAppServiceTests
{
    private static readonly DateTime BaseTime = new DateTime(
        2026,
        3,
        1,
        10,
        0,
        0,
        DateTimeKind.Utc
    );

    [Fact]
    public async Task GetListAsync_Should_Sort_And_Paginate_Logs()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        await SeedDefaultLogsAsync(app);

        var all = await GetListAsync(app, new GetAuditLogListInput());
        Assert.Equal(3, all.TotalCount);
        Assert.Equal(new[] { "carol", "bob", "alice" }, all.Items.Select(item => item.UserName).ToArray());

        var page = await GetListAsync(
            app,
            new GetAuditLogListInput { SkipCount = 1, MaxResultCount = 1 }
        );
        Assert.Equal(3, page.TotalCount);
        var item = Assert.Single(page.Items);
        Assert.Equal("bob", item.UserName);

        var defaultPageSize = await GetListAsync(
            app,
            new GetAuditLogListInput { SkipCount = 0, MaxResultCount = 10 }
        );
        Assert.Equal(3, defaultPageSize.TotalCount);
        Assert.Equal(3, defaultPageSize.Items.Count);

        var secondPage = await GetListAsync(
            app,
            new GetAuditLogListInput { SkipCount = 2, MaxResultCount = 10 }
        );
        Assert.Equal("alice", Assert.Single(secondPage.Items).UserName);
    }

    [Fact]
    public async Task GetListAsync_Should_Handle_Null_And_NonPositive_Paging_Input()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        await SeedDefaultLogsAsync(app);

        var results = await AuditLoggingTestHelper.WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<
                Volo.Abp.Domain.Repositories.IRepository<AuditLog, Guid>
            >();
            var service = new AuditLogAppService(repository);
            var nullInput = await service.GetListAsync(null!);
            var invalidPaging = await service.GetListAsync(
                new GetAuditLogListInput { SkipCount = -5, MaxResultCount = 0 }
            );
            return (nullInput, invalidPaging);
        });

        Assert.Equal(3, results.nullInput.TotalCount);
        Assert.Equal(3, results.nullInput.Items.Count);
        Assert.Equal(3, results.invalidPaging.TotalCount);
        Assert.Equal(3, results.invalidPaging.Items.Count);
    }

    [Fact]
    public async Task GetListAsync_Should_Apply_All_Filters()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        await SeedDefaultLogsAsync(app);

        var timeRange = await GetListAsync(
            app,
            new GetAuditLogListInput
            {
                StartTime = BaseTime.AddHours(1),
                EndTime = BaseTime.AddHours(2)
            }
        );
        Assert.Equal(new[] { "carol", "bob" }, timeRange.Items.Select(item => item.UserName).ToArray());

        var byUser = await GetListAsync(
            app,
            new GetAuditLogListInput { UserName = " bo " }
        );
        Assert.Equal("bob", Assert.Single(byUser.Items).UserName);

        var byMethod = await GetListAsync(
            app,
            new GetAuditLogListInput { HttpMethod = " POST " }
        );
        Assert.Equal(new[] { "carol", "alice" }, byMethod.Items.Select(item => item.UserName).ToArray());

        var byUrl = await GetListAsync(
            app,
            new GetAuditLogListInput { Url = "books" }
        );
        Assert.Equal(new[] { "carol", "alice" }, byUrl.Items.Select(item => item.UserName).ToArray());

        var byStatus = await GetListAsync(
            app,
            new GetAuditLogListInput { HttpStatusCode = 500 }
        );
        Assert.Equal("bob", Assert.Single(byStatus.Items).UserName);

        var withException = await GetListAsync(
            app,
            new GetAuditLogListInput { HasException = true }
        );
        Assert.Equal("bob", Assert.Single(withException.Items).UserName);

        var withoutException = await GetListAsync(
            app,
            new GetAuditLogListInput { HasException = false }
        );
        Assert.Equal(new[] { "carol", "alice" }, withoutException.Items.Select(item => item.UserName).ToArray());

        var byApplication = await GetListAsync(
            app,
            new GetAuditLogListInput { Filter = "  AppB  " }
        );
        Assert.Equal("bob", Assert.Single(byApplication.Items).UserName);

        var byUserFilter = await GetListAsync(
            app,
            new GetAuditLogListInput { Filter = "carol" }
        );
        Assert.Equal("carol", Assert.Single(byUserFilter.Items).UserName);

        var byMethodFilter = await GetListAsync(
            app,
            new GetAuditLogListInput { Filter = "POST" }
        );
        Assert.Equal(new[] { "carol", "alice" }, byMethodFilter.Items.Select(item => item.UserName).ToArray());

        var byUrlFilter = await GetListAsync(
            app,
            new GetAuditLogListInput { Filter = "/books/42" }
        );
        Assert.Equal("carol", Assert.Single(byUrlFilter.Items).UserName);
    }

    [Fact]
    public async Task GetListAsync_Should_Map_Audit_Log_Fields_And_Counts()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var info = CreateAuditInfo(
            "MapApp",
            "mapper",
            "POST",
            "https://localhost/api/map",
            201,
            BaseTime,
            withException: true,
            actionCount: 2,
            entityChangeCount: 1
        );
        await AuditLoggingTestHelper.SaveAuditAsync(app, info);

        var result = await GetListAsync(app, new GetAuditLogListInput());
        var item = Assert.Single(result.Items);
        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("MapApp", item.ApplicationName);
        Assert.Equal(info.UserId, item.UserId);
        Assert.Equal("mapper", item.UserName);
        Assert.Equal(info.ExecutionTime, item.ExecutionTime);
        Assert.Equal(info.ExecutionDuration, item.ExecutionDuration);
        Assert.Equal(info.ClientIpAddress, item.ClientIpAddress);
        Assert.Equal(info.ClientName, item.ClientName);
        Assert.Equal(info.BrowserInfo, item.BrowserInfo);
        Assert.Equal("POST", item.HttpMethod);
        Assert.Equal("https://localhost/api/map", item.Url);
        Assert.Equal(201, item.HttpStatusCode);
        Assert.True(item.HasException);
        Assert.Equal(2, item.ActionCount);
        Assert.Equal(1, item.EntityChangeCount);
    }

    [Fact]
    public async Task GetAsync_Should_Return_Ordered_Actions_Entity_Changes_And_Property_Changes()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var info = new AuditLogInfo
        {
            ApplicationName = "DetailApp",
            UserName = "detail-user",
            ExecutionTime = BaseTime,
            HttpMethod = "POST",
            Url = "https://localhost/api/detail",
            HttpStatusCode = 409,
            Comments = new List<string> { "comment" },
            Actions = new List<AuditLogActionInfo>
            {
                new AuditLogActionInfo
                {
                    ServiceName = "Service",
                    MethodName = "Later",
                    Parameters = "{\"password\":\"hidden\",\"value\":1}",
                    ExecutionTime = BaseTime.AddSeconds(20),
                    ExecutionDuration = 20
                },
                new AuditLogActionInfo
                {
                    ServiceName = "Service",
                    MethodName = "Earlier",
                    Parameters = "{\"value\":0}",
                    ExecutionTime = BaseTime.AddSeconds(10),
                    ExecutionDuration = 10
                }
            }
        };
        info.Exceptions.Add(new InvalidOperationException("detail failure"));

        var laterChange = new EntityChangeInfo
        {
            ChangeTime = BaseTime.AddSeconds(30),
            ChangeType = EntityChangeType.Deleted,
            EntityId = Guid.NewGuid().ToString(),
            EntityTypeFullName = "Detail.Book",
            PropertyChanges = new List<EntityPropertyChangeInfo>()
        };
        laterChange.PropertyChanges.Add(new EntityPropertyChangeInfo
        {
            PropertyName = "Title",
            PropertyTypeFullName = "System.String",
            OriginalValue = "Old",
            NewValue = null
        });
        var earlierChange = new EntityChangeInfo
        {
            ChangeTime = BaseTime.AddSeconds(5),
            ChangeType = EntityChangeType.Created,
            EntityId = Guid.NewGuid().ToString(),
            EntityTypeFullName = "Detail.Author",
            PropertyChanges = new List<EntityPropertyChangeInfo>
            {
                new EntityPropertyChangeInfo
                {
                    PropertyName = "Name",
                    PropertyTypeFullName = "System.String",
                    OriginalValue = null,
                    NewValue = "Author"
                }
            }
        };
        info.EntityChanges.Add(laterChange);
        info.EntityChanges.Add(earlierChange);

        await AuditLoggingTestHelper.SaveAuditAsync(app, info);

        var list = await GetListAsync(app, new GetAuditLogListInput { Filter = "DetailApp" });
        var id = Assert.Single(list.Items).Id;
        var detail = await AuditLoggingTestHelper.WithUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<IAuditLogAppService>().GetAsync(id)
        );

        Assert.Equal(id, detail.Id);
        Assert.Equal("DetailApp", detail.ApplicationName);
        Assert.Equal("detail-user", detail.UserName);
        Assert.Equal(409, detail.HttpStatusCode);
        Assert.True(detail.HasException);
        Assert.Contains("detail failure", detail.Exceptions);
        Assert.Equal("comment", detail.Comments);
        Assert.Equal(2, detail.ActionCount);
        Assert.Equal(2, detail.EntityChangeCount);

        Assert.Equal(new[] { "Earlier", "Later" }, detail.Actions.Select(action => action.MethodName).ToArray());
        Assert.Equal("{\"password\":\"***\",\"value\":1}", detail.Actions[1].Parameters);
        Assert.Equal(10, detail.Actions[0].ExecutionDuration);
        Assert.Equal(BaseTime.AddSeconds(20), detail.Actions[1].ExecutionTime);

        Assert.Equal(2, detail.EntityChanges.Count);
        Assert.Equal("Detail.Author", detail.EntityChanges[0].EntityTypeFullName);
        Assert.Equal("Created", detail.EntityChanges[0].ChangeType);
        Assert.Null(detail.EntityChanges[0].PropertyChanges[0].OriginalValue);
        Assert.Equal("Author", detail.EntityChanges[0].PropertyChanges[0].NewValue);
        Assert.Equal("Detail.Book", detail.EntityChanges[1].EntityTypeFullName);
        Assert.Equal("Deleted", detail.EntityChanges[1].ChangeType);
        Assert.Equal("Old", detail.EntityChanges[1].PropertyChanges[0].OriginalValue);
        Assert.Null(detail.EntityChanges[1].PropertyChanges[0].NewValue);
    }

    [Fact]
    public async Task GetAsync_Should_Throw_When_Audit_Log_Does_Not_Exist()
    {
        using var app = AuditLoggingTestHelper.CreateApp();
        var missingId = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            AuditLoggingTestHelper.WithUnitOfWorkAsync(
                app,
                services => services.GetRequiredService<IAuditLogAppService>().GetAsync(missingId)
            )
        );

        Assert.Equal(typeof(AuditLog), exception.EntityType);
    }

    private static async Task SeedDefaultLogsAsync(
        IAbpApplicationWithInternalServiceProvider app
    )
    {
        await AuditLoggingTestHelper.SaveAuditAsync(
            app,
            CreateAuditInfo(
                "AppA",
                "alice",
                "POST",
                "https://localhost/api/books",
                200,
                BaseTime,
                withException: false,
                actionCount: 1,
                entityChangeCount: 1
            )
        );
        await AuditLoggingTestHelper.SaveAuditAsync(
            app,
            CreateAuditInfo(
                "AppB",
                "bob",
                "GET",
                "https://localhost/api/authors",
                500,
                BaseTime.AddHours(1),
                withException: true,
                actionCount: 2,
                entityChangeCount: 0
            )
        );
        await AuditLoggingTestHelper.SaveAuditAsync(
            app,
            CreateAuditInfo(
                "AppA",
                "carol",
                "POST",
                "https://localhost/books/42",
                404,
                BaseTime.AddHours(2),
                withException: false,
                actionCount: 0,
                entityChangeCount: 0
            )
        );
    }

    private static AuditLogInfo CreateAuditInfo(
        string applicationName,
        string userName,
        string httpMethod,
        string url,
        int? statusCode,
        DateTime executionTime,
        bool withException,
        int actionCount,
        int entityChangeCount
    )
    {
        var info = new AuditLogInfo
        {
            ApplicationName = applicationName,
            UserId = Guid.NewGuid(),
            UserName = userName,
            ExecutionTime = executionTime,
            ExecutionDuration = 100,
            ClientIpAddress = "203.0.113.10",
            ClientName = "TestClient",
            BrowserInfo = "TestBrowser",
            HttpMethod = httpMethod,
            Url = url,
            HttpStatusCode = statusCode,
            Actions = new List<AuditLogActionInfo>()
        };

        if (withException)
        {
            info.Exceptions.Add(new InvalidOperationException("failure"));
        }

        for (var i = 0; i < actionCount; i++)
        {
            info.Actions.Add(
                new AuditLogActionInfo
                {
                    ServiceName = "TestService",
                    MethodName = "Action" + i,
                    Parameters = "{}",
                    ExecutionTime = executionTime.AddMilliseconds(i),
                    ExecutionDuration = 10
                }
            );
        }

        for (var i = 0; i < entityChangeCount; i++)
        {
            info.EntityChanges.Add(
                new EntityChangeInfo
                {
                    ChangeTime = executionTime.AddMilliseconds(i),
                    ChangeType = EntityChangeType.Created,
                    EntityId = Guid.NewGuid().ToString(),
                    EntityTypeFullName = "Test.Entity",
                    PropertyChanges = new List<EntityPropertyChangeInfo>()
                }
            );
        }

        return info;
    }

    private static Task<PagedResultDto<AuditLogDto>> GetListAsync(
        IAbpApplicationWithInternalServiceProvider app,
        GetAuditLogListInput input
    )
    {
        return AuditLoggingTestHelper.WithUnitOfWorkAsync(
            app,
            services => services.GetRequiredService<IAuditLogAppService>().GetListAsync(input)
        );
    }
}
