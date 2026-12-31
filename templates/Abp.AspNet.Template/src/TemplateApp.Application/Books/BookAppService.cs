using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TemplateApp.Authors;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.ObjectExtending;

namespace TemplateApp.Books;

[Authorize(TemplatePrefixPermissions.Books.Default)]
public class BookAppService : ApplicationService, IBookAppService
{
    private readonly IBookRepository _bookRepository;
    private readonly IAuthorRepository _authorRepository;
    private readonly IEntityCache<BookDto, Guid> _bookCache;

    public BookAppService(
        IBookRepository bookRepository,
        IAuthorRepository authorRepository,
        IEntityCache<BookDto, Guid> bookCache)
    {
        _bookRepository = bookRepository;
        _authorRepository = authorRepository;
        _bookCache = bookCache;
    }

    public virtual async Task<PagedResultDto<BookDto>> GetListAsync(GetBookListDto input)
    {
        input ??= new GetBookListDto();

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

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            items = items
                .Where(book =>
                    book.Name.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    book.AuthorName.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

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
        var dto = await _bookCache.GetAsync(id);
        var author = await _authorRepository.FindAsync(dto.AuthorId);
        dto.AuthorName = author?.Name ?? string.Empty;
        return dto;
    }

    [Authorize(TemplatePrefixPermissions.Books.Create)]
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

        input.MapExtraPropertiesTo(book);
        await _bookRepository.InsertAsync(book, autoSave: true);
        return MapToDto(book, author.Name);
    }

    [Authorize(TemplatePrefixPermissions.Books.Update)]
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

        input.MapExtraPropertiesTo(book);
        await _bookRepository.UpdateAsync(book, autoSave: true);
        return MapToDto(book, author.Name);
    }

    [Authorize(TemplatePrefixPermissions.Books.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _bookRepository.DeleteAsync(id, autoSave: true);
    }

    protected virtual List<BookDto> SortBooks(List<BookDto> books, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return books.OrderByDescending(book => book.PublishDate).ToList();
        }

        var firstSort = sorting!
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstSort))
        {
            return books.OrderByDescending(book => book.PublishDate).ToList();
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
                return books.OrderByDescending(book => book.PublishDate).ToList();
        }
    }

    protected virtual BookDto MapToDto(Book book, string? authorName = null)
    {
        var dto = ObjectMapper.Map<Book, BookDto>(book);
        if (authorName != null)
        {
            dto.AuthorName = authorName;
        }

        return dto;
    }
}
