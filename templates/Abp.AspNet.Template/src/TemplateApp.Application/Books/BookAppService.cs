using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities.Caching;

namespace TemplateApp.Books;

[Authorize(TemplatePrefixPermissions.Books.Default)]
public class BookAppService : ApplicationService, IBookAppService
{
    private readonly IBookRepository _bookRepository;
    private readonly IEntityCache<BookDto, Guid> _bookCache;

    public BookAppService(IBookRepository bookRepository, IEntityCache<BookDto, Guid> bookCache)
    {
        _bookRepository = bookRepository;
        _bookCache = bookCache;
    }

    public virtual async Task<PagedResultDto<BookDto>> GetListAsync(GetBookListDto input)
    {
        input ??= new GetBookListDto();

        var books = await _bookRepository.GetListAsync();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            books = books
                .Where(book =>
                    book.Name.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    book.AuthorName.IndexOf(input.Filter!, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        var sorted = SortBooks(books, input.Sorting);

        var totalCount = sorted.Count;
        var items = sorted
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapToDto)
            .ToList();

        return new PagedResultDto<BookDto>(totalCount, items);
    }

    public virtual async Task<BookDto> GetAsync(Guid id)
    {
        return await _bookCache.GetAsync(id);
    }

    [Authorize(TemplatePrefixPermissions.Books.Create)]
    public virtual async Task<BookDto> CreateAsync(CreateUpdateBookDto input)
    {
        var book = new Book(
            GuidGenerator.Create(),
            input.Name,
            input.Type,
            input.PublishDate,
            input.Price,
            input.AuthorName,
            CurrentTenant.Id
        );

        await _bookRepository.InsertAsync(book, autoSave: true);
        return MapToDto(book);
    }

    [Authorize(TemplatePrefixPermissions.Books.Update)]
    public virtual async Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input)
    {
        var book = await _bookRepository.GetAsync(id);
        book.Name = input.Name;
        book.Type = input.Type;
        book.PublishDate = input.PublishDate;
        book.Price = input.Price;
        book.AuthorName = input.AuthorName;

        await _bookRepository.UpdateAsync(book, autoSave: true);
        return MapToDto(book);
    }

    [Authorize(TemplatePrefixPermissions.Books.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _bookRepository.DeleteAsync(id, autoSave: true);
    }

    protected virtual List<Book> SortBooks(List<Book> books, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return books.OrderByDescending(book => book.CreationTime).ToList();
        }

        var firstSort = sorting!
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstSort))
        {
            return books.OrderByDescending(book => book.CreationTime).ToList();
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
            case "authorname":
                return (descending ? books.OrderByDescending(book => book.AuthorName) : books.OrderBy(book => book.AuthorName)).ToList();
            case "creationtime":
                return (descending ? books.OrderByDescending(book => book.CreationTime) : books.OrderBy(book => book.CreationTime)).ToList();
            default:
                return books.OrderByDescending(book => book.CreationTime).ToList();
        }
    }

    protected virtual BookDto MapToDto(Book book)
    {
        return ObjectMapper.Map<Book, BookDto>(book);
    }
}
