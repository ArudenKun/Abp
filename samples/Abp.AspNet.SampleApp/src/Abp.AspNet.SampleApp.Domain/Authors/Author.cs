using System;
using Volo.Abp;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Abp.AspNet.SampleApp.Authors;

public class Author : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private string? _extraPropertiesJson;

    /// <summary>
    /// EF6 storage column for <see cref="Volo.Abp.Data.IHasExtraProperties.ExtraProperties"/>.
    /// </summary>
    public string? ExtraPropertiesJson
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

    public Guid? TenantId { get; set; }

    public string Name { get; private set; } = string.Empty;

    public DateTime BirthDate { get; set; }

    public string ShortBio { get; set; } = string.Empty;

    protected Author()
    {
    }

    public Author(
        Guid id,
        string name,
        DateTime birthDate,
        string? shortBio = null,
        Guid? tenantId = null)
        : base(id)
    {
        SetName(name);
        BirthDate = birthDate;
        ShortBio = shortBio ?? string.Empty;
        TenantId = tenantId;
    }

    public Author ChangeName(string name)
    {
        SetName(name);
        return this;
    }

    private void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: 64);
    }
}
