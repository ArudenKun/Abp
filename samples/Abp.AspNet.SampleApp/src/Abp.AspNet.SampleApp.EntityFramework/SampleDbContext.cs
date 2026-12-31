using System.Data.Entity;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity.EntityFramework;

namespace Abp.AspNet.SampleApp;

[DisableConventionalRegistration]
public class SampleDbContext : AbpIdentityDbContext<SampleDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public SampleDbContext()
        : base("Default")
    {
    }

    public SampleDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}
