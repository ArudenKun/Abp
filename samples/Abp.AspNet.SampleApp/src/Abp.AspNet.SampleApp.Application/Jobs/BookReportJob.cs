using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;

namespace Abp.AspNet.SampleApp.Jobs;

public class BookReportJob : AsyncBackgroundJob<BookReportJobArgs>, ITransientDependency
{
    private readonly IBookRepository _bookRepository;
    private readonly IEmailSender _emailSender;
    private readonly BookStatisticsStore _statisticsStore;
    private readonly ILogger<BookReportJob> _logger;

    public BookReportJob(
        IBookRepository bookRepository,
        IEmailSender emailSender,
        BookStatisticsStore statisticsStore,
        ILogger<BookReportJob> logger
    )
    {
        _bookRepository = bookRepository;
        _emailSender = emailSender;
        _statisticsStore = statisticsStore;
        _logger = logger;
    }

    public override async Task ExecuteAsync(BookReportJobArgs args)
    {
        var books = await _bookRepository.GetListAsync();
        var orderedBooks = books.OrderBy(book => book.Name).ToList();
        var html = BuildHtmlReport(orderedBooks);

        _statisticsStore.RecordReportRun(
            orderedBooks.Count,
            string.IsNullOrWhiteSpace(args.Email) ? null : args.Email
        );

        if (!string.IsNullOrWhiteSpace(args.Email))
        {
            await _emailSender.SendAsync(
                args.Email!,
                "SampleApp book report",
                html,
                isBodyHtml: true
            );

            _logger.LogInformation(
                "Book report with {BookCount} books sent to {Email}.",
                orderedBooks.Count,
                args.Email
            );
        }
        else
        {
            _logger.LogInformation(
                "Book report generated for {BookCount} books (no email requested).",
                orderedBooks.Count
            );
        }
    }

    private static string BuildHtmlReport(System.Collections.Generic.IReadOnlyList<Book> books)
    {
        var builder = new StringBuilder();
        builder.Append("<h1>SampleApp Book Report</h1>");
        builder.Append("<p>Total books: ");
        builder.Append(books.Count);
        builder.Append("</p>");

        if (books.Count == 0)
        {
            builder.Append("<p>No books found.</p>");
            return builder.ToString();
        }

        builder.Append(
            "<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\">"
                + "<thead><tr>"
                + "<th>Name</th><th>Type</th><th>Publish Date</th><th>Price</th><th>Author</th>"
                + "</tr></thead><tbody>"
        );

        foreach (var book in books)
        {
            builder.Append("<tr>");
            builder.Append("<td>").Append(WebUtility.HtmlEncode(book.Name)).Append("</td>");
            builder.Append("<td>").Append(book.Type).Append("</td>");
            builder.Append("<td>")
                .Append(book.PublishDate.ToString("yyyy-MM-dd"))
                .Append("</td>");
            builder.Append("<td>")
                .Append(book.Price.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))
                .Append("</td>");
            builder.Append("<td>").Append(WebUtility.HtmlEncode(book.AuthorName)).Append("</td>");
            builder.Append("</tr>");
        }

        builder.Append("</tbody></table>");
        return builder.ToString();
    }
}
