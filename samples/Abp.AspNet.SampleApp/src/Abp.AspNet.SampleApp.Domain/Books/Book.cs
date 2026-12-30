using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Abp.AspNet.SampleApp.Books;

public class Book : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public BookType Type { get; set; }

    public DateTime PublishDate { get; set; }

    public float Price { get; set; }

    public string AuthorName { get; set; } = string.Empty;

    protected Book()
    {
    }

    public Book(
        Guid id,
        string name,
        BookType type,
        DateTime publishDate,
        float price,
        string authorName,
        Guid? tenantId = null)
        : base(id)
    {
        Name = name;
        Type = type;
        PublishDate = publishDate;
        Price = price;
        AuthorName = authorName;
        TenantId = tenantId;
    }
}
