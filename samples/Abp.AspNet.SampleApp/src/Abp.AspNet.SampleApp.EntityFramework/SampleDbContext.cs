using System.Data.Entity;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.SettingManagement;

namespace Abp.AspNet.SampleApp;

[DisableConventionalRegistration]
public class SampleDbContext : AbpIdentityDbContext<SampleDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public DbSet<Author> Authors { get; set; } = null!;

    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    public DbSet<AuditLogAction> AuditLogActions { get; set; } = null!;

    public DbSet<EntityChange> EntityChanges { get; set; } = null!;

    public DbSet<EntityPropertyChange> EntityPropertyChanges { get; set; } = null!;

    public DbSet<Setting> Settings { get; set; } = null!;

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureAuditLogging();
        modelBuilder.ConfigureSettingManagement();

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

    public SampleDbContext()
        : base("Default")
    {
    }

    public SampleDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}
