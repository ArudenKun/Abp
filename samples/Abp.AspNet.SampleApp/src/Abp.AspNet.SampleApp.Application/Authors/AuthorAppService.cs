using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Books;
using Abp.AspNet.SampleApp.Shared;
using Microsoft.Extensions.Caching.Distributed;
using MiniExcelLibs;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectExtending;

namespace Abp.AspNet.SampleApp.Authors;

[Authorize(SampleAppPermissions.Authors.Default)]
public class AuthorAppService : ApplicationService, IAuthorAppService
{
    private readonly IAuthorRepository _authorRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IDistributedCache<AuthorExcelDownloadTokenCacheItem, string> _excelDownloadTokenCache;

    public AuthorAppService(
        IAuthorRepository authorRepository,
        IBookRepository bookRepository,
        IDistributedCache<AuthorExcelDownloadTokenCacheItem, string> excelDownloadTokenCache)
    {
        _authorRepository = authorRepository;
        _bookRepository = bookRepository;
        _excelDownloadTokenCache = excelDownloadTokenCache;
    }

    public virtual async Task<PagedResultDto<AuthorDto>> GetListAsync(GetAuthorListDto input)
    {
        input ??= new GetAuthorListDto();

        var authors = await _authorRepository.GetListAsync();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            authors = authors
                .Where(author =>
                    author.Name.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    author.ShortBio.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        var sorted = SortAuthors(authors, input.Sorting);
        var totalCount = sorted.Count;
        var items = sorted
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapToDto)
            .ToList();

        return new PagedResultDto<AuthorDto>(totalCount, items);
    }

    public virtual async Task<AuthorDto> GetAsync(Guid id)
    {
        var author = await _authorRepository.GetAsync(id);
        return MapToDto(author);
    }

    [Authorize(SampleAppPermissions.Authors.Create)]
    public virtual async Task<AuthorDto> CreateAsync(CreateUpdateAuthorDto input)
    {
        var author = new Author(
            GuidGenerator.Create(),
            input.Name,
            input.BirthDate,
            input.ShortBio,
            CurrentTenant.Id
        );

        input.MapExtraPropertiesTo(author);
        await _authorRepository.InsertAsync(author, autoSave: true);
        return MapToDto(author);
    }

    [Authorize(SampleAppPermissions.Authors.Update)]
    public virtual async Task<AuthorDto> UpdateAsync(Guid id, CreateUpdateAuthorDto input)
    {
        var author = await _authorRepository.GetAsync(id);
        author.ChangeName(input.Name);
        author.BirthDate = input.BirthDate;
        author.ShortBio = input.ShortBio ?? string.Empty;
        author.ConcurrencyStamp = input.ConcurrencyStamp;
        input.MapExtraPropertiesTo(author);

        await _authorRepository.UpdateAsync(author, autoSave: true);
        return MapToDto(author);
    }

    [Authorize(SampleAppPermissions.Authors.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var books = await _bookRepository.GetListAsync();
        if (books.Any(book => book.AuthorId == id))
        {
            throw new UserFriendlyException("This author has books and cannot be deleted.");
        }

        await _authorRepository.DeleteAsync(id, autoSave: true);
    }

    [AllowAnonymous]
    public virtual async Task<byte[]> GetListAsExcelFileAsync(AuthorExcelDownloadDto input)
    {
        var downloadToken = await _excelDownloadTokenCache.GetAsync(input.DownloadToken);
        if (downloadToken == null || input.DownloadToken != downloadToken.Token)
        {
            throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
        }

        var authors = SortAuthors(await _authorRepository.GetListAsync(), input.Sorting)
            .Select(author => new AuthorExcelDto
            {
                Name = author.Name,
                BirthDate = author.BirthDate,
                ShortBio = author.ShortBio
            }).ToList();

        using var memoryStream = new MemoryStream();
        await memoryStream.SaveAsAsync(authors);
        memoryStream.Seek(0, SeekOrigin.Begin);
        return memoryStream.ToArray();
    }

    public virtual async Task<DownloadTokenResultDto> GetDownloadTokenAsync()
    {
        var token = GuidGenerator.Create().ToString("N");
        await _excelDownloadTokenCache.SetAsync(
            token,
            new AuthorExcelDownloadTokenCacheItem { Token = token },
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            });
        return new DownloadTokenResultDto { Token = token };
    }
    protected virtual List<Author> SortAuthors(List<Author> authors, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return authors.OrderBy(author => author.Name).ToList();
        }

        var firstSort = sorting!
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstSort))
        {
            return authors.OrderBy(author => author.Name).ToList();
        }

        var tokens = firstSort!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "name":
                return (descending ? authors.OrderByDescending(author => author.Name) : authors.OrderBy(author => author.Name)).ToList();
            case "birthdate":
                return (descending ? authors.OrderByDescending(author => author.BirthDate) : authors.OrderBy(author => author.BirthDate)).ToList();
            case "creationtime":
                return (descending ? authors.OrderByDescending(author => author.CreationTime) : authors.OrderBy(author => author.CreationTime)).ToList();
            default:
                return authors.OrderBy(author => author.Name).ToList();
        }
    }

    protected virtual AuthorDto MapToDto(Author author)
    {
        var dto = ObjectMapper.Map<Author, AuthorDto>(author);
        dto.CreationTime = author.CreationTime;
        dto.LastModificationTime = author.LastModificationTime;
        return dto;
    }
}
