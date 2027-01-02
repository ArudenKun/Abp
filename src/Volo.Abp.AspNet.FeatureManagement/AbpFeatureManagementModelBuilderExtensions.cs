using System.Data.Entity;

namespace Volo.Abp.FeatureManagement;

public static class AbpFeatureManagementModelBuilderExtensions
{
    public static void ConfigureFeatureManagement(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var featureGroup = modelBuilder.Entity<FeatureGroupDefinitionRecord>();
        featureGroup.ToTable("AbpFeatureGroups");
        featureGroup.HasKey(x => x.Id);
        featureGroup.Ignore(x => x.ExtraProperties);
        featureGroup.Property(x => x.Name).IsRequired().HasMaxLength(128);
        featureGroup.Property(x => x.DisplayName).HasMaxLength(256);
        featureGroup.HasIndex(x => x.Name).IsUnique();

        var feature = modelBuilder.Entity<FeatureDefinitionRecord>();
        feature.ToTable("AbpFeatures");
        feature.HasKey(x => x.Id);
        feature.Ignore(x => x.ExtraProperties);
        feature.Property(x => x.GroupName).IsRequired().HasMaxLength(128);
        feature.Property(x => x.Name).IsRequired().HasMaxLength(128);
        feature.Property(x => x.ParentName).HasMaxLength(128);
        feature.Property(x => x.DisplayName).HasMaxLength(256);
        feature.Property(x => x.Description).HasMaxLength(512);
        feature.Property(x => x.DefaultValue).HasMaxLength(4096);
        feature.Property(x => x.AllowedProviders).HasMaxLength(1024);
        feature.Property(x => x.ValueType).HasMaxLength(128);
        feature.HasIndex(x => x.Name).IsUnique();

        var featureValue = modelBuilder.Entity<FeatureValue>();
        featureValue.ToTable("AbpFeatureValues");
        featureValue.HasKey(x => x.Id);
        featureValue.Property(x => x.Name).IsRequired().HasMaxLength(128);
        featureValue.Property(x => x.Value).IsRequired().HasMaxLength(4096);
        featureValue.Property(x => x.ProviderName).IsRequired().HasMaxLength(64);
        featureValue.Property(x => x.ProviderKey).IsRequired().HasMaxLength(256);
        featureValue
            .HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey })
            .IsUnique();
    }
}
