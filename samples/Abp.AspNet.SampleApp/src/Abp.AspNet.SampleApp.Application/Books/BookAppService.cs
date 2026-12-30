using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Abp.AspNet.SampleApp.Books;

public class BookAppService : ApplicationService, IBookAppService
{
    private readonly IBookRepository _bookRepository;

    public BookAppService(IBookRepository bookRepository)
    {
        _bookRepository = bookRepository;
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

        var sorted = input.Sorting?.Trim().ToLowerInvariant() switch
        {
            "name" => books.OrderBy(book => book.Name).ToList(),
            "name desc" => books.OrderByDescending(book => book.Name).ToList(),
            "price" => books.OrderBy(book => book.Price).ToList(),
            "price desc" => books.OrderByDescending(book => book.Price).ToList(),
            "authorname" => books.OrderBy(book => book.AuthorName).ToList(),
            "authorname desc" => books.OrderByDescending(book => book.AuthorName).ToList(),
            _ => books.OrderByDescending(book => book.CreationTime).ToList()
        };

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
        var book = await _bookRepository.GetAsync(id);
        return MapToDto(book);
    }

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

    public virtual async Task DeleteAsync(Guid id)
    {
        await _bookRepository.DeleteAsync(id, autoSave: true);
    }

    protected virtual BookDto MapToDto(Book book)
    {
        return new BookDto
        {
            Id = book.Id,
            Name = book.Name,
            Type = book.Type,
            PublishDate = book.PublishDate,
            Price = book.Price,
            AuthorName = book.AuthorName
        };
    }
}
