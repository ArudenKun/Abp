using System.Data.Entity;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Data;
using Volo.Abp.EntityFramework.DependencyInjection;
using Xunit;

namespace Volo.Abp.EntityFramework.Tests;

[ConnectionStringName("AttributedDb")]
public class AttributedDbContext : DbContext
{
    public AttributedDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}

public class UnattributedDbContext : DbContext
{
    public UnattributedDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}

public class ConnectionStringNameFallbackTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Server=.;Database=DefaultDb;Trusted_Connection=True";
            options.ConnectionStrings["AttributedDb"] =
                "Server=.;Database=AttributedDb;Trusted_Connection=True";
            options.ConnectionStrings["ExplicitDb"] =
                "Server=.;Database=ExplicitDb;Trusted_Connection=True";
        });
        services.AddTransient<IConnectionStringResolver, DefaultConnectionStringResolver>();
        services.AddAbpDbContext<AttributedDbContext>(options => options.UseSqlServer());
        services.AddAbpDbContext<UnattributedDbContext>(options => options.UseSqlServer());
        services.AddAbpDbContext<AttributedDbContext>(options => options.UseSqlServer("ExplicitDb"));
        return services.BuildServiceProvider();
    }

    [Fact]
    public void UseSqlServer_Should_Use_ConnectionStringNameAttribute_When_Name_Is_Not_Specified()
    {
        using var provider = BuildProvider();
        using var context = provider.GetRequiredService<AttributedDbContext>();

        Assert.Contains("AttributedDb", context.Database.Connection.ConnectionString);
    }

    [Fact]
    public void UseSqlServer_Should_Fall_Back_To_Default_When_No_Attribute_And_No_Name()
    {
        using var provider = BuildProvider();
        using var context = provider.GetRequiredService<UnattributedDbContext>();

        Assert.Contains("DefaultDb", context.Database.Connection.ConnectionString);
    }

    [Fact]
    public void UseSqlServer_Should_Prefer_Explicit_ConnectionStringName_Over_Attribute()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings["AttributedDb"] =
                "Server=.;Database=AttributedDb;Trusted_Connection=True";
            options.ConnectionStrings["ExplicitDb"] =
                "Server=.;Database=ExplicitDb;Trusted_Connection=True";
        });
        services.AddTransient<IConnectionStringResolver, DefaultConnectionStringResolver>();
        services.AddAbpDbContext<AttributedDbContext>(options => options.UseSqlServer("ExplicitDb"));

        using var provider = services.BuildServiceProvider();
        using var context = provider.GetRequiredService<AttributedDbContext>();

        Assert.Contains("ExplicitDb", context.Database.Connection.ConnectionString);
    }
}
