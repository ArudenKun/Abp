using System.Data.Entity;
using TemplateApp.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity.EntityFramework;

namespace TemplateApp;

[DisableConventionalRegistration]
public class TemplatePrefixDbContext : AbpIdentityDbContext<TemplatePrefixDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public TemplatePrefixDbContext()
        : base("Default")
    {
    }

    public TemplatePrefixDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}
