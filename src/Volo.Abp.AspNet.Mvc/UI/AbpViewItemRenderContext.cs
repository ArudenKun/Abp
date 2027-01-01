using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.UI;

public interface IAbpViewItemRenderer
{
    Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context);
}

public class AbpViewItemRenderContext
{
    public ViewContext ViewContext { get; }

    public IServiceProvider ServiceProvider { get; }

    public object? Model { get; }

    public IDictionary<string, object> Arguments { get; }

    public AbpViewItemRenderContext(
        ViewContext viewContext,
        IServiceProvider serviceProvider,
        object? model = null,
        IDictionary<string, object>? arguments = null)
    {
        ViewContext = viewContext;
        ServiceProvider = serviceProvider;
        Model = model;
        Arguments = arguments ?? new Dictionary<string, object>();
    }
}

internal static class AbpViewItemRenderHelper
{
    public static IHtmlString Render(
        ViewContext viewContext,
        IServiceProvider services,
        IViewRenderer viewRenderer,
        string? partialViewName,
        Type? componentType,
        object? model,
        string? defaultViewName = null)
    {
        if (!string.IsNullOrWhiteSpace(partialViewName))
        {
            return viewRenderer.RenderPartial(viewContext, partialViewName!, model);
        }

        if (componentType == null)
        {
            return new HtmlString(string.Empty);
        }

        var instance = services.GetService(componentType);
        if (instance == null)
        {
            try
            {
                instance = Activator.CreateInstance(componentType);
            }
            catch (Exception ex)
            {
                throw new AbpException(
                    $"Could not create view item component '{componentType.FullName}'.",
                    ex
                );
            }
        }

        if (instance is IAbpViewItemRenderer renderer)
        {
            return AsyncHelper.RunSync(() => renderer.RenderAsync(
                new AbpViewItemRenderContext(viewContext, services, model)
            ));
        }

        if (string.IsNullOrWhiteSpace(defaultViewName))
        {
            var componentName = componentType.Name;
            if (componentName.EndsWith("ViewComponent", StringComparison.Ordinal))
            {
                componentName = componentName.Substring(
                    0,
                    componentName.Length - "ViewComponent".Length
                );
            }

            defaultViewName = "~/Views/Shared/Components/" + componentName + "/Default.cshtml";
        }

        return viewRenderer.RenderPartial(viewContext, defaultViewName!, model);
    }
}
