using System.Data.Entity;

namespace Volo.Abp.BlobStoring.Database;

public static class AbpBlobStoringDatabaseModelBuilderExtensions
{
    public static void ConfigureBlobStoring(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var container = modelBuilder.Entity<DatabaseBlobContainer>();
        container.ToTable("AbpBlobContainers");
        container.HasKey(x => x.Id);
        container.Ignore(x => x.ExtraProperties);
        container.Property(x => x.Name).IsRequired().HasMaxLength(128);
        container.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();

        var blob = modelBuilder.Entity<DatabaseBlob>();
        blob.ToTable("AbpBlobs");
        blob.HasKey(x => x.Id);
        blob.Ignore(x => x.ExtraProperties);
        blob.Property(x => x.Name).IsRequired().HasMaxLength(128);
        blob.Property(x => x.Content).IsRequired();
        blob.HasIndex(x => new { x.ContainerId, x.Name }).IsUnique();
    }
}
