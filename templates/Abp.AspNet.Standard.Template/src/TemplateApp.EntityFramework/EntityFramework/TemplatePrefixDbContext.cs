using System.Data.Entity;
using TemplateApp.Authors;
using TemplateApp.Books;
using Volo.Abp.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.OpenIddict;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace TemplateApp.EntityFramework;

[DisableConventionalRegistration]
public class TemplatePrefixDbContext : AbpIdentityDbContext<TemplatePrefixDbContext>
{
    public DbSet<Book> Books { get; set; } = null!;

    public DbSet<Author> Authors { get; set; } = null!;

    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    public DbSet<AuditLogAction> AuditLogActions { get; set; } = null!;

    public DbSet<EntityChange> EntityChanges { get; set; } = null!;

    public DbSet<EntityPropertyChange> EntityPropertyChanges { get; set; } = null!;

    public DbSet<AuditLogExcelFile> AuditLogExcelFiles { get; set; } = null!;

    public DbSet<Setting> Settings { get; set; } = null!;

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureAuditLogging();
        modelBuilder.ConfigureSettingManagement();
        modelBuilder.ConfigureFeatureManagement();
        modelBuilder.ConfigureBlobStoring();
        modelBuilder.ConfigureBackgroundJobs();
        modelBuilder.ConfigureTenantManagement();
        modelBuilder.ConfigureOpenIddict();

        var author = modelBuilder.Entity<Author>();
        author.ToTable(TemplatePrefixConsts.DbTablePrefix + "Authors", TemplatePrefixConsts.DbSchema);
        author.HasKey(x => x.Id);
        author.Property(x => x.Name).IsRequired().HasMaxLength(AuthorConsts.MaxNameLength);
        author.Property(x => x.ShortBio).HasMaxLength(AuthorConsts.MaxShortBioLength);
        author.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        author.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);

        var book = modelBuilder.Entity<Book>();
        book.ToTable(TemplatePrefixConsts.DbTablePrefix + "Books", TemplatePrefixConsts.DbSchema);
        book.HasKey(x => x.Id);
        book.Property(x => x.Name).IsRequired().HasMaxLength(128);
        book.Property(x => x.AuthorId).IsRequired();
        book.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        book.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        book.HasIndex(x => x.AuthorId).HasName("IX_AppBooks_AuthorId");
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
