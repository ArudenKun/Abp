using System;
using System.Data.Entity;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Guids;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

[DependsOn(typeof(AbpAutofacModule), typeof(AbpEntityFrameworkModule))]
public class DbContextPropertyInjectionTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings["InjectedDb"] =
                "Server=.;Database=AbpPropertyInjectionTest;Trusted_Connection=True";
        });

        context.Services.AddAbpDbContext<SqlServerInjectedDbContext>(options =>
        {
            options.UseSqlServer("InjectedDb");
        });
        context.Services.AddAbpDbContext<TypeRegisteredInjectedDbContext>();
    }
}

[DisableConventionalRegistration]
public class SqlServerInjectedDbContext : AbpDbContext<SqlServerInjectedDbContext>
{
    public SqlServerInjectedDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}

[DisableConventionalRegistration]
public class TypeRegisteredInjectedDbContext : AbpDbContext<TypeRegisteredInjectedDbContext>
{
    public TypeRegisteredInjectedDbContext()
        : base("Server=.;Database=AbpTypeRegisteredPropertyInjection;Trusted_Connection=True")
    {
    }
}

public class DbContextPropertyInjectionTests
{
    [Fact]
    public void Type_Registered_DbContext_Should_Receive_LazyServiceProvider_By_Property_Injection()
    {
        using var app = CreateApp();
        using var scope = app.ServiceProvider.CreateScope();

        using var dbContext = scope.ServiceProvider
            .GetRequiredService<TypeRegisteredInjectedDbContext>();

        Assert.NotNull(dbContext.LazyServiceProvider);
        Assert.NotNull(
            dbContext.LazyServiceProvider!.LazyGetRequiredService<IGuidGenerator>()
        );
    }

    [Fact]
    public async Task UseSqlServer_Factory_Created_DbContext_Should_Receive_LazyServiceProvider()
    {
        using var app = CreateApp();
        using var scope = app.ServiceProvider.CreateScope();
        var unitOfWorkManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        using var uow = unitOfWorkManager.Begin(
            new AbpUnitOfWorkOptions { IsTransactional = false }
        );
        var provider = scope.ServiceProvider
            .GetRequiredService<IDbContextProvider<SqlServerInjectedDbContext>>();
        var dbContext = await provider.GetDbContextAsync();

        Assert.NotNull(dbContext.LazyServiceProvider);
        Assert.NotNull(
            dbContext.LazyServiceProvider!.LazyGetRequiredService<IGuidGenerator>()
        );
    }

    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<DbContextPropertyInjectionTestModule>(
            options => options.UseAutofac()
        );
        app.Initialize();
        return app;
    }
}
