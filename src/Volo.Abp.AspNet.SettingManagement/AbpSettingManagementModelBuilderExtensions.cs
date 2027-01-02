using System.Data.Entity;
using Volo.Abp.SettingManagement;

namespace Volo.Abp.SettingManagement;

public static class AbpSettingManagementModelBuilderExtensions
{
    public static void ConfigureSettingManagement(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var setting = modelBuilder.Entity<Setting>();
        setting.ToTable("AbpSettings");
        setting.HasKey(x => x.Id);
        setting.Property(x => x.Name).IsRequired().HasMaxLength(128);
        setting.Property(x => x.Value).IsRequired().HasMaxLength(2048);
        setting.Property(x => x.ProviderName).HasMaxLength(64);
        setting.Property(x => x.ProviderKey).HasMaxLength(64);
        setting
            .HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey })
            .HasName("IX_AbpSettings_Name_ProviderName_ProviderKey")
            .IsUnique();

        var definition = modelBuilder.Entity<SettingDefinitionRecord>();
        definition.ToTable("AbpSettingDefinitions");
        definition.HasKey(x => x.Id);
        definition.Ignore(x => x.ExtraProperties);
        definition.Property(x => x.Name).IsRequired().HasMaxLength(128);
        definition.Property(x => x.DisplayName).IsRequired().HasMaxLength(256);
        definition.Property(x => x.Description).HasMaxLength(512);
        definition.Property(x => x.DefaultValue).HasMaxLength(2048);
        definition.Property(x => x.Providers).HasMaxLength(1024);
        definition.HasIndex(x => x.Name).HasName("IX_AbpSettingDefinitions_Name").IsUnique();
    }
}
