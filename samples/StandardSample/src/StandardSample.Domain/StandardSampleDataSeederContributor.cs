using System;
using System.Threading.Tasks;
using StandardSample.Authors;
using StandardSample.Books;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace StandardSample;

public class StandardSampleDataSeederContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IRepository<Book, Guid> _bookRepository;
    private readonly IRepository<Author, Guid> _authorRepository;

    public StandardSampleDataSeederContributor(
        IRepository<Book, Guid> bookRepository,
        IRepository<Author, Guid> authorRepository
    )
    {
        _bookRepository = bookRepository;
        _authorRepository = authorRepository;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await SeedBooksAsync();
    }

    protected virtual async Task SeedBooksAsync()
    {
        var georgeOrwell = await GetOrCreateAuthorAsync(
            "George Orwell",
            new DateTime(1903, 6, 25),
            "English novelist, essayist, journalist and critic.");
        var douglasAdams = await GetOrCreateAuthorAsync(
            "Douglas Adams",
            new DateTime(1952, 3, 11),
            "English author, humorist, and screenwriter.");

        if (await _bookRepository.GetCountAsync() <= 0)
        {
            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "1984",
                    BookType.Dystopia,
                    new DateTime(1949, 6, 8),
                    19.84f,
                    georgeOrwell.Id
                ),
                autoSave: true
            );

            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "The Hitchhiker's Guide to the Galaxy",
                    BookType.ScienceFiction,
                    new DateTime(1995, 9, 27),
                    42.0f,
                    douglasAdams.Id
                ),
                autoSave: true
            );
        }
    }

    private async Task<Author> GetOrCreateAuthorAsync(
        string name,
        DateTime birthDate,
        string shortBio)
    {
        var author = await _authorRepository.FindAsync(x => x.Name == name);
        if (author != null)
        {
            return author;
        }

        return await _authorRepository.InsertAsync(
            new Author(Guid.NewGuid(), name, birthDate, shortBio),
            autoSave: true
        );
    }
}
