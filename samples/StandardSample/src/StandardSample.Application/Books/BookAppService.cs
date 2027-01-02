using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using MiniExcelLibs;
using StandardSample.Authors;
using StandardSample.Permissions;
using StandardSample.Shared;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Volo.Abp.Content;
using Volo.Abp.Domain.Repositories;

namespace StandardSample.Books;

[Authorize(StandardSamplePermissions.Books.Default)]
public class BookAppService : StandardSampleAppService, IBookAppService
{
    private readonly IRepository<Book, Guid> _bookRepository;
    private readonly IRepository<Author, Guid> _authorRepository;
    private readonly IDistributedCache<BookExcelDownloadTokenCacheItem, string> _excelDownloadTokenCache;

    public BookAppService(
        IRepository<Book, Guid> bookRepository,
        IRepository<Author, Guid> authorRepository,
        IDistributedCache<BookExcelDownloadTokenCacheItem, string> excelDownloadTokenCache)
    {
        _bookRepository = bookRepository;
        _authorRepository = authorRepository;
        _excelDownloadTokenCache = excelDownloadTokenCache;
    }

    public virtual async Task<PagedResultDto<BookDto>> GetListAsync(
        PagedAndSortedResultRequestDto input)
    {
        input ??= new PagedAndSortedResultRequestDto();

        var books = await _bookRepository.GetListAsync();
        var authors = (await _authorRepository.GetListAsync())
            .ToDictionary(author => author.Id, author => author.Name);

        var items = books
            .Select(book =>
            {
                var dto = MapToDto(book);
                dto.AuthorName = authors.TryGetValue(book.AuthorId, out var authorName)
                    ? authorName
                    : string.Empty;
                return dto;
            })
            .ToList();

        items = SortBooks(items, input.Sorting);

        var totalCount = items.Count;
        var paged = items
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        return new PagedResultDto<BookDto>(totalCount, paged);
    }

    public virtual async Task<BookDto> GetAsync(Guid id)
    {
        var book = await _bookRepository.GetAsync(id);
        var author = await _authorRepository.FindAsync(book.AuthorId);
        return MapToDto(book, author?.Name ?? string.Empty);
    }

    [Authorize(StandardSamplePermissions.Books.Create)]
    public virtual async Task<BookDto> CreateAsync(CreateUpdateBookDto input)
    {
        var author = await _authorRepository.FindAsync(input.AuthorId);
        if (author == null)
        {
            throw new UserFriendlyException("Selected author was not found.");
        }

        var book = new Book(
            GuidGenerator.Create(),
            input.Name,
            input.Type,
            input.PublishDate,
            input.Price,
            input.AuthorId,
            CurrentTenant.Id
        );

        await _bookRepository.InsertAsync(book, autoSave: true);
        return MapToDto(book, author.Name);
    }

    [Authorize(StandardSamplePermissions.Books.Edit)]
    public virtual async Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input)
    {
        var author = await _authorRepository.FindAsync(input.AuthorId);
        if (author == null)
        {
            throw new UserFriendlyException("Selected author was not found.");
        }

        var book = await _bookRepository.GetAsync(id);
        book.Name = input.Name;
        book.Type = input.Type;
        book.PublishDate = input.PublishDate;
        book.Price = input.Price;
        book.AuthorId = input.AuthorId;
        book.ConcurrencyStamp = input.ConcurrencyStamp;

        await _bookRepository.UpdateAsync(book, autoSave: true);
        return MapToDto(book, author.Name);
    }

    [Authorize(StandardSamplePermissions.Books.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _bookRepository.DeleteAsync(id, autoSave: true);
    }

    public virtual async Task<ListResultDto<AuthorLookupDto>> GetAuthorLookupAsync()
    {
        var authors = await _authorRepository.GetListAsync();
        return new ListResultDto<AuthorLookupDto>(
            authors.OrderBy(author => author.Name).Select(author => new AuthorLookupDto
            {
                Id = author.Id,
                Name = author.Name
            }).ToList()
        );
    }

    [AllowAnonymous]
    public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(BookExcelDownloadDto input)
    {
        var downloadToken = await _excelDownloadTokenCache.GetAsync(input.DownloadToken);
        if (downloadToken == null || input.DownloadToken != downloadToken.Token)
        {
            throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
        }

        var books = await _bookRepository.GetListAsync();
        var authors = (await _authorRepository.GetListAsync())
            .ToDictionary(author => author.Id, author => author.Name);

        var items = SortBooks(
            books.Select(book => MapToDto(
                book,
                authors.TryGetValue(book.AuthorId, out var authorName) ? authorName : string.Empty
            )).ToList(),
            input.Sorting
        );
        var rows = items.Select(book => new BookExcelDto
        {
            Name = book.Name,
            AuthorName = book.AuthorName,
            Type = book.Type,
            PublishDate = book.PublishDate,
            Price = book.Price
        }).ToList();

        var memoryStream = new MemoryStream();
        await memoryStream.SaveAsAsync(rows);
        memoryStream.Seek(0, SeekOrigin.Begin);
        return new RemoteStreamContent(
            memoryStream,
            "Books.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        );
    }

    public virtual async Task<DownloadTokenResultDto> GetDownloadTokenAsync()
    {
        var token = GuidGenerator.Create().ToString("N");
        await _excelDownloadTokenCache.SetAsync(
            token,
            new BookExcelDownloadTokenCacheItem { Token = token },
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            });
        return new DownloadTokenResultDto { Token = token };
    }

    protected virtual List<BookDto> SortBooks(List<BookDto> books, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return books.OrderBy(book => book.Name).ToList();
        }

        var firstSort = sorting!
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstSort))
        {
            return books.OrderBy(book => book.Name).ToList();
        }

        var tokens = firstSort!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "name":
                return (descending ? books.OrderByDescending(book => book.Name) : books.OrderBy(book => book.Name)).ToList();
            case "type":
                return (descending ? books.OrderByDescending(book => book.Type) : books.OrderBy(book => book.Type)).ToList();
            case "publishdate":
                return (descending ? books.OrderByDescending(book => book.PublishDate) : books.OrderBy(book => book.PublishDate)).ToList();
            case "price":
                return (descending ? books.OrderByDescending(book => book.Price) : books.OrderBy(book => book.Price)).ToList();
            case "authorid":
                return (descending ? books.OrderByDescending(book => book.AuthorId) : books.OrderBy(book => book.AuthorId)).ToList();
            case "authorname":
                return (descending ? books.OrderByDescending(book => book.AuthorName) : books.OrderBy(book => book.AuthorName)).ToList();
            default:
                return books.OrderBy(book => book.Name).ToList();
        }
    }

    protected virtual BookDto MapToDto(Book book, string? authorName = null)
    {
        var dto = ObjectMapper.Map<Book, BookDto>(book);
        dto.CreationTime = book.CreationTime;
        dto.LastModificationTime = book.LastModificationTime;
        if (authorName != null)
        {
            dto.AuthorName = authorName;
        }

        return dto;
    }
}
