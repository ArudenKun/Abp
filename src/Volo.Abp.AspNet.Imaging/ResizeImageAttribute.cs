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
/// Resizes image action arguments before the MVC 5 or Web API 2 action executes.
/// Supports <see cref="System.Web.HttpPostedFileBase"/>, <see cref="System.IO.Stream"/>,
/// <see cref="byte"/> arrays and <see cref="System.Collections.Generic.IEnumerable{T}"/> of bytes.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public class ResizeImageAttribute : System.Web.Mvc.ActionFilterAttribute, System.Web.Http.Filters.IActionFilter
{
    public uint? Width { get; }

    public uint? Height { get; }

    public ImageResizeMode Mode { get; set; }

    public string[] Parameters { get; }

    public ResizeImageAttribute(uint width, uint height, params string[] parameters)
    {
        Width = width;
        Height = height;
        Parameters = parameters ?? Array.Empty<string>();
    }

    public ResizeImageAttribute(uint size, params string[] parameters)
        : this(size, size, parameters)
    {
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
        var imageResizer = (IImageResizer)AbpImageServiceResolver.GetMvcService(
            typeof(IImageResizer),
            filterContext.HttpContext
        );

        await AbpImageFilterProcessor.ResizeValueAsync(
            filterContext.ActionParameters,
            Parameters,
            imageResizer,
            Width,
            Height,
            Mode
        ).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> ProcessWebApiAsync(
        HttpActionContext actionContext,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var imageResizer = (IImageResizer)AbpImageServiceResolver.GetWebApiService(
            typeof(IImageResizer),
            actionContext
        );

        await AbpImageFilterProcessor.ResizeValueAsync(
            actionContext.ActionArguments,
            Parameters,
            imageResizer,
            Width,
            Height,
            Mode
        ).ConfigureAwait(false);

        return await continuation().ConfigureAwait(false);
    }
}
