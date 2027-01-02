using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Volo.Abp;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;

namespace Volo.Abp.TenantManagement;

public class Tenant : FullAuditedAggregateRoot<Guid>, IHasConcurrencyStamp
{
    private string? _extraPropertiesJson;

    /// <summary>
    /// EF6 storage column for <see cref="Volo.Abp.Data.IHasExtraProperties.ExtraProperties"/>.
    /// </summary>
    public virtual string? ExtraPropertiesJson
    {
        get => _extraPropertiesJson;
        set
        {
            if (string.Equals(_extraPropertiesJson, value, StringComparison.Ordinal))
            {
                return;
            }

            _extraPropertiesJson = value;
            this.LoadExtraPropertiesFromJson(value);
        }
    }

    public virtual string Name { get; set; } = string.Empty;

    public virtual string NormalizedName { get; set; } = string.Empty;

    public virtual int EntityVersion { get; set; }

    public virtual List<TenantConnectionString> ConnectionStrings { get; set; } =
        new List<TenantConnectionString>();

    protected Tenant()
    {
    }

    public Tenant(Guid id, string name, string normalizedName)
        : base(id)
    {
        SetName(name);
        SetNormalizedName(normalizedName);
        ConnectionStrings = new List<TenantConnectionString>();
    }

    public virtual string? FindDefaultConnectionString()
    {
        return FindConnectionString(ConnectionStringNameConsts.Default);
    }

    public virtual string? FindConnectionString(string name)
    {
        return ConnectionStrings.FirstOrDefault(x => x.Name == name)?.Value;
    }

    public virtual void SetDefaultConnectionString(string value)
    {
        SetConnectionString(ConnectionStringNameConsts.Default, value);
    }

    public virtual void SetConnectionString(string name, string value)
    {
        var connectionString = ConnectionStrings.FirstOrDefault(x => x.Name == name);
        if (connectionString != null)
        {
            connectionString.SetValue(value);
            return;
        }

        ConnectionStrings.Add(new TenantConnectionString(Id, name, value));
    }

    public virtual void RemoveDefaultConnectionString()
    {
        RemoveConnectionString(ConnectionStringNameConsts.Default);
    }

    public virtual void RemoveConnectionString(string name)
    {
        var connectionString = ConnectionStrings.FirstOrDefault(x => x.Name == name);
        if (connectionString != null)
        {
            ConnectionStrings.Remove(connectionString);
        }
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            TenantConsts.MaxNameLength
        );
    }

    public virtual void SetNormalizedName(string normalizedName)
    {
        NormalizedName = normalizedName;
    }
}

internal static class ConnectionStringNameConsts
{
    public const string Default = "Default";
}

public class TenantConnectionString : Entity
{
    public virtual Guid TenantId { get; set; }

    public virtual string Name { get; set; } = string.Empty;

    public virtual string Value { get; set; } = string.Empty;

    protected TenantConnectionString()
    {
    }

    public TenantConnectionString(Guid tenantId, string name, string value)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            TenantConnectionStringConsts.MaxNameLength
        );
        SetValue(value);
    }

    public virtual void SetValue(string value)
    {
        Value = Check.NotNullOrWhiteSpace(
            value,
            nameof(value),
            TenantConnectionStringConsts.MaxValueLength
        );
    }

    public override object[] GetKeys()
    {
        return new object[] { TenantId, Name };
    }
}

public static class AbpTenantManagementModelBuilderExtensions
{
    public static void ConfigureTenantManagement(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var tenant = modelBuilder.Entity<Tenant>();
        tenant.ToTable("AbpTenants");
        tenant.HasKey(x => x.Id);
        tenant.Ignore(x => x.ConnectionStrings);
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
