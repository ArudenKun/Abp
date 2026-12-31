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
        setting.Property(x => x.Name).IsRequired().HasMaxLength(256);
        setting.Property(x => x.Value).IsRequired().HasMaxLength(4096);
        setting.Property(x => x.ProviderName).HasMaxLength(64);
        setting.Property(x => x.ProviderKey).HasMaxLength(256);
        setting.HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey }).IsUnique();
    }
}
