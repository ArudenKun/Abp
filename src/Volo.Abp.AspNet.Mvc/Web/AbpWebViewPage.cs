using System;
using System.Web.Mvc;
using System.Web.Routing;

namespace Volo.Abp.AspNet.Mvc.Web;

/// <summary>
/// Base Razor view page that makes <see cref="WebViewPage.Url"/> culture-aware when
/// route-based localization is enabled.
/// </summary>
public abstract class AbpWebViewPage : WebViewPage
{
    public new UrlHelper Url
    {
        get
        {
            var urlHelper = base.Url;
            var requestContext = ViewContext?.RequestContext;
            if (urlHelper == null)
            {
                if (requestContext == null)
                {
                    return base.Url;
                }

                urlHelper = new UrlHelper(requestContext, RouteTable.Routes);
                base.Url = urlHelper;
            }

            var wrapped = Localization.AbpCultureUrlHelper.Wrap(
                urlHelper,
                requestContext,
                ViewContext?.HttpContext
            );
            if (!ReferenceEquals(urlHelper, wrapped))
            {
                base.Url = wrapped;
            }

            return wrapped;
        }
        set => base.Url = value;
    }
}

/// <summary>
/// Strongly typed base Razor view page that makes <see cref="WebViewPage{TModel}.Url"/>
/// culture-aware when route-based localization is enabled.
/// </summary>
public abstract class AbpWebViewPage<TModel> : WebViewPage<TModel>
{
    public new UrlHelper Url
    {
        get
        {
            var urlHelper = base.Url;
            var requestContext = ViewContext?.RequestContext;
            if (urlHelper == null)
            {
                if (requestContext == null)
                {
                    return base.Url;
                }

                urlHelper = new UrlHelper(requestContext, RouteTable.Routes);
                base.Url = urlHelper;
            }

            var wrapped = Localization.AbpCultureUrlHelper.Wrap(
                urlHelper,
                requestContext,
                ViewContext?.HttpContext
            );
            if (!ReferenceEquals(urlHelper, wrapped))
            {
                base.Url = wrapped;
            }

            return wrapped;
        }
        set => base.Url = value;
    }
}
