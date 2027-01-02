using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Http.Controllers;
using Volo.Abp;
using Volo.Abp.Threading;

namespace Volo.Abp.Imaging;

/// <summary>
/// Compresses image action arguments before the MVC 5 or Web API 2 action executes.
/// Supports <see cref="System.Web.HttpPostedFileBase"/>, <see cref="System.IO.Stream"/>,
/// <see cref="byte"/> arrays and <see cref="System.Collections.Generic.IEnumerable{T}"/> of bytes.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public class CompressImageAttribute : System.Web.Mvc.ActionFilterAttribute, System.Web.Http.Filters.IActionFilter
{
    public string[] Parameters { get; }

    public CompressImageAttribute(params string[] parameters)
    {
        Parameters = parameters ?? Array.Empty<string>();
    }

    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        AsyncHelper.RunSync(() => ProcessMvcAsync(filterContext));
    }

    public Task<HttpResponseMessage> ExecuteActionFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<HttpResponseMessage>> continuation)
    {
        return ProcessWebApiAsync(actionContext, continuation);
    }

    private async Task ProcessMvcAsync(ActionExecutingContext filterContext)
    {
        var imageCompressor = (IImageCompressor)AbpImageServiceResolver.GetMvcService(
            typeof(IImageCompressor),
            filterContext.HttpContext
        );

        await AbpImageFilterProcessor.CompressValueAsync(
            filterContext.ActionParameters,
            Parameters,
            imageCompressor
        ).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> ProcessWebApiAsync(
        HttpActionContext actionContext,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var imageCompressor = (IImageCompressor)AbpImageServiceResolver.GetWebApiService(
            typeof(IImageCompressor),
            actionContext
        );

        await AbpImageFilterProcessor.CompressValueAsync(
            actionContext.ActionArguments,
            Parameters,
            imageCompressor
        ).ConfigureAwait(false);

        return await continuation().ConfigureAwait(false);
    }
}
