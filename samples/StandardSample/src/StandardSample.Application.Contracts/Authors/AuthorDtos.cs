using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using StandardSample.Shared;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;

namespace StandardSample.Authors;

public class AuthorDto : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
{
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; }

    [Display(Name = "Short bio")]
    [DataType(DataType.MultilineText)]
    public string? ShortBio { get; set; }
}

public class CreateUpdateAuthorDto : IHasConcurrencyStamp
{
    [ScaffoldColumn(false)]
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Required]
    [StringLength(AuthorConsts.MaxNameLength)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; } = DateTime.Now;

    [StringLength(AuthorConsts.MaxShortBioLength)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Short bio")]
    public string? ShortBio { get; set; }
}

public class AuthorExcelDto
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string? ShortBio { get; set; }
}

public class AuthorExcelDownloadDto
{
    public string DownloadToken { get; set; } = string.Empty;
    public string? Sorting { get; set; }
}

public interface IAuthorAppService :
    ICrudAppService<AuthorDto, Guid, PagedAndSortedResultRequestDto, CreateUpdateAuthorDto>
{
    Task<IRemoteStreamContent> GetListAsExcelFileAsync(AuthorExcelDownloadDto input);

    Task<DownloadTokenResultDto> GetDownloadTokenAsync();
}
