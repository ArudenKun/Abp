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
        featureGroup.Property(x => x.DisplayName).IsRequired().HasMaxLength(256);
        featureGroup.HasIndex(x => x.Name).HasName("IX_AbpFeatureGroups_Name").IsUnique();

        var feature = modelBuilder.Entity<FeatureDefinitionRecord>();
        feature.ToTable("AbpFeatures");
        feature.HasKey(x => x.Id);
        feature.Ignore(x => x.ExtraProperties);
        feature.Property(x => x.GroupName).IsRequired().HasMaxLength(128);
        feature.Property(x => x.Name).IsRequired().HasMaxLength(128);
        feature.Property(x => x.ParentName).HasMaxLength(128);
        feature.Property(x => x.DisplayName).IsRequired().HasMaxLength(256);
        feature.Property(x => x.Description).HasMaxLength(256);
        feature.Property(x => x.DefaultValue).HasMaxLength(256);
        feature.Property(x => x.AllowedProviders).HasMaxLength(256);
        feature.Property(x => x.ValueType).HasMaxLength(2048);
        feature.HasIndex(x => x.GroupName).HasName("IX_AbpFeatures_GroupName");
        feature.HasIndex(x => x.Name).HasName("IX_AbpFeatures_Name").IsUnique();

        var featureValue = modelBuilder.Entity<FeatureValue>();
        featureValue.ToTable("AbpFeatureValues");
        featureValue.HasKey(x => x.Id);
        featureValue.Property(x => x.Name).IsRequired().HasMaxLength(128);
        featureValue.Property(x => x.Value).IsRequired().HasMaxLength(128);
        featureValue.Property(x => x.ProviderName).HasMaxLength(64);
        featureValue.Property(x => x.ProviderKey).HasMaxLength(64);
        featureValue
            .HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey })
            .HasName("IX_AbpFeatureValues_Name_ProviderName_ProviderKey")
            .IsUnique();
    }
}
