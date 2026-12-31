using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace Abp.AspNet.SampleApp.Books;

public class BookEntityChangeEventHandler
    : ILocalEventHandler<EntityChangedEventData<Book>>, ITransientDependency
{
    private readonly ILogger<BookEntityChangeEventHandler> _logger;

    public BookEntityChangeEventHandler(ILogger<BookEntityChangeEventHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleEventAsync(EntityChangedEventData<Book> eventData)
    {
        _logger.LogInformation(
            "Book entity changed event handled: {BookId} - {BookName}",
            eventData.Entity.Id,
            eventData.Entity.Name
        );
        return Task.CompletedTask;
    }
}
