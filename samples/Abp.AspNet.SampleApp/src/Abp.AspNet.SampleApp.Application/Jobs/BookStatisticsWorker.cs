using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace Abp.AspNet.SampleApp.Jobs;

public class BookStatisticsWorker : AsyncPeriodicBackgroundWorkerBase
{
    public BookStatisticsWorker(
        AbpAsyncTimer timer,
        IServiceScopeFactory serviceScopeFactory
    )
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60_000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var bookRepository = workerContext.ServiceProvider.GetRequiredService<IBookRepository>();
        var statisticsStore = workerContext.ServiceProvider.GetRequiredService<BookStatisticsStore>();

        var books = await bookRepository.GetListAsync();
        statisticsStore.RecordWorkerRun(books.Count);

        Logger.LogInformation(
            "BookStatisticsWorker executed. Total books: {BookCount}.",
            books.Count
        );
    }
}
