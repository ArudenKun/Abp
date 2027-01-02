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
        container.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        container
            .HasIndex(x => new { x.TenantId, x.Name })
            .HasName("IX_AbpBlobContainers_TenantId_Name");

        var blob = modelBuilder.Entity<DatabaseBlob>();
        blob.ToTable("AbpBlobs");
        blob.HasKey(x => x.Id);
        blob.Ignore(x => x.ExtraProperties);
        blob.Property(x => x.Name).IsRequired().HasMaxLength(256);
        blob.Property(x => x.Content).HasMaxLength(2147483647);
        blob.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        blob.HasIndex(x => x.ContainerId).HasName("IX_AbpBlobs_ContainerId");
        blob.HasIndex(x => new { x.TenantId, x.ContainerId, x.Name })
            .HasName("IX_AbpBlobs_TenantId_ContainerId_Name");
    }
}
