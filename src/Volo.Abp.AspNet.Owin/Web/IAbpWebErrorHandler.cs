using System;
using System.Web;

namespace Volo.Abp.AspNet.Owin.Web;

/// <summary>
/// Handles unhandled exceptions that reach <see cref="System.Web.HttpApplication.Error"/>.
/// Implementations can transfer the request to an application-provided friendly error page.
/// </summary>
public interface IAbpWebErrorHandler
{
    /// <summary>
    /// Attempts to handle the exception. Returns <c>true</c> when a response/transfer was started
    /// and the standard ASP.NET error pipeline should not run.
    /// </summary>
    bool TryHandle(HttpContextBase httpContext, Exception exception);
}
