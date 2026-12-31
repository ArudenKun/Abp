using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TemplateApp.Books;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectExtending;

namespace TemplateApp.Authors;

[Authorize(TemplatePrefixPermissions.Authors.Default)]
public class AuthorAppService : ApplicationService, IAuthorAppService
{
    private readonly IAuthorRepository _authorRepository;
    private readonly IBookRepository _bookRepository;

    public AuthorAppService(
        IAuthorRepository authorRepository,
        IBookRepository bookRepository)
    {
        _authorRepository = authorRepository;
        _bookRepository = bookRepository;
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

    [Authorize(TemplatePrefixPermissions.Authors.Create)]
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

    [Authorize(TemplatePrefixPermissions.Authors.Update)]
    public virtual async Task<AuthorDto> UpdateAsync(Guid id, CreateUpdateAuthorDto input)
    {
        var author = await _authorRepository.GetAsync(id);
        author.ChangeName(input.Name);
        author.BirthDate = input.BirthDate;
        author.ShortBio = input.ShortBio ?? string.Empty;
        input.MapExtraPropertiesTo(author);

        await _authorRepository.UpdateAsync(author, autoSave: true);
        return MapToDto(author);
    }

    [Authorize(TemplatePrefixPermissions.Authors.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var books = await _bookRepository.GetListAsync();
        if (books.Any(book => book.AuthorId == id))
        {
            throw new UserFriendlyException("This author has books and cannot be deleted.");
        }

        await _authorRepository.DeleteAsync(id, autoSave: true);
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
        return ObjectMapper.Map<Author, AuthorDto>(author);
    }
}
