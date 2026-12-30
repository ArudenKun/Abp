using System.Data.Common;
using System.Data.Entity;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.EntityFramework6;

namespace Abp.AspNet.SampleApp;

public class SampleDbContext : AbpDbContext<SampleDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public SampleDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }
}
