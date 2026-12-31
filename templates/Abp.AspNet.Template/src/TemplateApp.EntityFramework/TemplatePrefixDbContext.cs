using System.Data.Entity;
using TemplateApp.Authors;
using TemplateApp.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity.EntityFramework;

namespace TemplateApp;

[DisableConventionalRegistration]
public class TemplatePrefixDbContext : AbpIdentityDbContext<TemplatePrefixDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public DbSet<Author> Authors { get; set; } = null!;

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var author = modelBuilder.Entity<Author>();
        author.ToTable("Authors");
        author.HasKey(x => x.Id);
        author.Property(x => x.Name).IsRequired().HasMaxLength(64);
        author.Property(x => x.ShortBio).HasMaxLength(256);

        var book = modelBuilder.Entity<Book>();
        book.ToTable("Books");
        book.HasKey(x => x.Id);
        book.Property(x => x.Name).IsRequired().HasMaxLength(128);
        book.Property(x => x.AuthorId).IsRequired();
        book.HasIndex(x => x.AuthorId);
    }

    public TemplatePrefixDbContext()
        : base("Default")
    {
    }

    public TemplatePrefixDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}
