using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Auditing;

namespace Volo.Abp.AspNet.Auditing;

/// <summary>
/// OWIN equivalent of modern ABP's <c>AspNetCoreAuditLogContributor</c>.
/// Contributes HTTP method, URL, client IP/browser info and the response status code to audit logs.
/// </summary>
public class OwinAuditLogContributor : AuditLogContributor
{
    public override void PreContribute(AuditLogContributionContext context)
    {
        var owinContext = context.ServiceProvider.GetService<IOwinContextAccessor>()?.Context;
        if (owinContext == null)
        {
            return;
        }

        var request = owinContext.Request;

        if (context.AuditInfo.HttpMethod == null)
        {
            context.AuditInfo.HttpMethod = request.Method;
        }

        if (context.AuditInfo.Url == null)
        {
            context.AuditInfo.Url = GetUrl(request);
        }

        var clientInfoProvider = context.ServiceProvider.GetService<IWebClientInfoProvider>();
        if (clientInfoProvider == null)
        {
            return;
        }

        if (context.AuditInfo.ClientIpAddress == null)
        {
            context.AuditInfo.ClientIpAddress = clientInfoProvider.ClientIpAddress;
        }

        if (context.AuditInfo.BrowserInfo == null)
        {
            context.AuditInfo.BrowserInfo = clientInfoProvider.BrowserInfo;
        }
    }

    public override void PostContribute(AuditLogContributionContext context)
    {
        if (context.AuditInfo.HttpStatusCode != null)
        {
            return;
        }

        var owinContext = context.ServiceProvider.GetService<IOwinContextAccessor>()?.Context;
        if (owinContext == null)
        {
            return;
        }

        if (context.AuditInfo.Exceptions.Any())
        {
            var statusCodeFinder = context.ServiceProvider.GetService<IHttpExceptionStatusCodeFinder>();
            if (statusCodeFinder != null)
            {
                foreach (var exception in context.AuditInfo.Exceptions)
                {
                    context.AuditInfo.HttpStatusCode = (int)statusCodeFinder.GetStatusCode(owinContext, exception);
                }

                if (context.AuditInfo.HttpStatusCode != null)
                {
                    return;
                }
            }
        }

        context.AuditInfo.HttpStatusCode = owinContext.Response.StatusCode;
    }

    protected virtual string? GetUrl(IOwinRequest request)
    {
        try
        {
            var uri = request.Uri;
            if (uri != null && uri.IsAbsoluteUri)
            {
                return uri.AbsoluteUri;
            }
        }
        catch (Exception)
        {
            // Uri cannot be built when the Host header is missing; use the parts below.
        }

        var pathAndQuery = (request.PathBase.Value ?? string.Empty) +
                           (request.Path.Value ?? string.Empty) +
                           (request.QueryString.Value ?? string.Empty);

        var host = request.Host.Value;
        return string.IsNullOrWhiteSpace(host)
            ? pathAndQuery
            : request.Scheme + "://" + host + pathAndQuery;
    }
}
