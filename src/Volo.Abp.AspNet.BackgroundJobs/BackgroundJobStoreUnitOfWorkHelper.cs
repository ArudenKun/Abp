using System;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace Volo.Abp.BackgroundJobs;

internal static class BackgroundJobStoreUnitOfWorkHelper
{
    public static async Task<T> WithUnitOfWorkAsync<T>(
        this IUnitOfWorkManager unitOfWorkManager,
        Func<Task<T>> action
    )
    {
        if (unitOfWorkManager.Current != null)
        {
            return await action();
        }

        using (var uow = unitOfWorkManager.Begin(new AbpUnitOfWorkOptions()))
        {
            var result = await action();
            await uow.CompleteAsync();
            return result;
        }
    }

    public static async Task WithUnitOfWorkAsync(
        this IUnitOfWorkManager unitOfWorkManager,
        Func<Task> action
    )
    {
        if (unitOfWorkManager.Current != null)
        {
            await action();
            return;
        }

        using (var uow = unitOfWorkManager.Begin(new AbpUnitOfWorkOptions()))
        {
            await action();
            await uow.CompleteAsync();
        }
    }
}
