using System.Data.Entity;
using StandardSample.Authors;
using StandardSample.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.SettingManagement;

namespace StandardSample.EntityFramework;

[DisableConventionalRegistration]
public class StandardSampleDbContext : AbpIdentityDbContext<StandardSampleDbContext>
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
        modelBuilder.ConfigureFeatureManagement();
        modelBuilder.ConfigureBlobStoring();
        modelBuilder.ConfigureBackgroundJobs();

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

    public StandardSampleDbContext()
        : base("Default")
    {
    }

    public StandardSampleDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }
}
