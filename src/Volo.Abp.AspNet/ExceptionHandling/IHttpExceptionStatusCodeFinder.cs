using System;
using System.Net;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.ExceptionHandling;

/// <summary>
/// Finds the HTTP status code for an exception thrown during an OWIN request.
/// </summary>
public interface IHttpExceptionStatusCodeFinder
{
    HttpStatusCode GetStatusCode(IOwinContext? context, Exception exception);
}
