using System;
using Volo.Abp.AspNet.ObjectExtending;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Abp.AspNet.SampleApp.Books;

public class Book : FullAuditedAggregateRoot<Guid>, IMultiTenant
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

    public string Name { get; set; } = string.Empty;

    public BookType Type { get; set; }

    public DateTime PublishDate { get; set; }

    public float Price { get; set; }

    public Guid AuthorId { get; set; }

    protected Book()
    {
    }

    public Book(
        Guid id,
        string name,
        BookType type,
        DateTime publishDate,
        float price,
        Guid authorId,
        Guid? tenantId = null)
        : base(id)
    {
        Name = name;
        Type = type;
        PublishDate = publishDate;
        Price = price;
        AuthorId = authorId;
        TenantId = tenantId;
    }
}
