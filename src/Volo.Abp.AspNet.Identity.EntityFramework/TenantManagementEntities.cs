using System;
using System.Data.Entity;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.TenantManagement;

public class Tenant : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual string Name { get; set; } = string.Empty;
    public virtual string NormalizedName { get; set; } = string.Empty;
    public virtual int EntityVersion { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
    public virtual DateTime? LastModificationTime { get; set; }
    public virtual Guid? LastModifierId { get; set; }
    public virtual bool IsDeleted { get; set; }
    public virtual Guid? DeleterId { get; set; }
    public virtual DateTime? DeletionTime { get; set; }
}

public class TenantConnectionString : Entity
{
    public virtual Guid TenantId { get; set; }
    public virtual string Name { get; set; } = string.Empty;
    public virtual string Value { get; set; } = string.Empty;

    public override object[] GetKeys() => new object[] { TenantId, Name };
}

public static class AbpTenantManagementModelBuilderExtensions
{
    public static void ConfigureTenantManagement(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var tenant = modelBuilder.Entity<Tenant>();
        tenant.ToTable("AbpTenants");
        tenant.HasKey(x => x.Id);
        tenant.Property(x => x.Name).IsRequired().HasMaxLength(64);
        tenant.Property(x => x.NormalizedName).IsRequired().HasMaxLength(64);
        tenant.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        tenant.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        tenant.HasIndex(x => x.Name).HasName("IX_AbpTenants_Name");
        tenant.HasIndex(x => x.NormalizedName).HasName("IX_AbpTenants_NormalizedName");

        var connectionString = modelBuilder.Entity<TenantConnectionString>();
        connectionString.ToTable("AbpTenantConnectionStrings");
        connectionString.HasKey(x => new { x.TenantId, x.Name });
        connectionString.Property(x => x.Name).IsRequired().HasMaxLength(64);
        connectionString.Property(x => x.Value).IsRequired().HasMaxLength(1024);
    }
}
