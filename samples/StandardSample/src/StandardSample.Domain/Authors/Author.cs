using System;
using Volo.Abp;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Domain.Entities.Auditing;

namespace StandardSample.Authors;

public class Author : FullAuditedAggregateRoot<Guid>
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
        string? shortBio = null)
        : base(id)
    {
        SetName(name);
        BirthDate = birthDate;
        ShortBio = shortBio ?? string.Empty;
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
