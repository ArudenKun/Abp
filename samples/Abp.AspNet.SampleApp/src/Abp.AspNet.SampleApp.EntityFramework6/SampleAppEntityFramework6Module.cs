using System;
using System.Data.Common;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.EntityFramework6;
using Volo.Abp.EntityFramework6.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace Abp.AspNet.SampleApp;

[DependsOn(typeof(AbpEntityFramework6Module), typeof(SampleAppDomainModule))]
public class SampleAppEntityFramework6Module : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<SampleDbContext>(options =>
        {
            options.AddDefaultRepositories();
        });

        context.Services.AddTransient<IBookRepository, BookRepository>();
    }

    public override async Task OnPostApplicationInitializationAsync(
        ApplicationInitializationContext context
    )
    {
        await base.OnPostApplicationInitializationAsync(context);

        using var scope = context.ServiceProvider.CreateScope();

        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        var bookRepository = scope.ServiceProvider.GetRequiredService<IBookRepository>();

        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });

        if ((await bookRepository.GetListAsync()).Count == 0)
        {
            await bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Clean Architecture",
                    BookType.Classic,
                    new DateTime(2017, 9, 20),
                    42.50f,
                    "Robert C. Martin"
                )
            );

            await bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Dune",
                    BookType.ScienceFiction,
                    new DateTime(1965, 8, 1),
                    19.90f,
                    "Frank Herbert"
                )
            );
        }

        await uow.CompleteAsync();
    }
}
