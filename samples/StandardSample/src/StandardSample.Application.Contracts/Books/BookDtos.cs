using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using StandardSample.Shared;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;

namespace StandardSample.Books;

public class BookDto : AuditedEntityDto<Guid>, IHasConcurrencyStamp
{
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    public Guid AuthorId { get; set; }

    [Display(Name = "Author name")]
    public string AuthorName { get; set; } = string.Empty;

    [Display(Name = "Type")]
    public BookType Type { get; set; }

    [Display(Name = "Publish date")]
    public DateTime PublishDate { get; set; }

    [Display(Name = "Price")]
    public float Price { get; set; }
}

public class CreateUpdateBookDto : IHasConcurrencyStamp
{
    [ScaffoldColumn(false)]
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Author")]
    public Guid AuthorId { get; set; }

    [Required]
    [Display(Name = "Type")]
    public BookType Type { get; set; } = BookType.Undefined;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Publish date")]
    public DateTime PublishDate { get; set; } = DateTime.Now;

    [Required]
    [Display(Name = "Price")]
    public float Price { get; set; }
}

public class AuthorLookupDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
}

public class BookExcelDto
{
    public string Name { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public BookType Type { get; set; }
    public DateTime PublishDate { get; set; }
    public float Price { get; set; }
}

public class BookExcelDownloadDto
{
    public string DownloadToken { get; set; } = string.Empty;
    public string? Sorting { get; set; }
}

public interface IBookAppService :
    ICrudAppService<BookDto, Guid, PagedAndSortedResultRequestDto, CreateUpdateBookDto>
{
    Task<ListResultDto<AuthorLookupDto>> GetAuthorLookupAsync();

    Task<IRemoteStreamContent> GetListAsExcelFileAsync(BookExcelDownloadDto input);

    Task<DownloadTokenResultDto> GetDownloadTokenAsync();
}
