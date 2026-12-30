using System;
using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.ExceptionHandling;

/// <summary>
/// Default status code mapping, mirroring modern ABP's <c>DefaultHttpExceptionStatusCodeFinder</c>.
/// </summary>
public class DefaultHttpExceptionStatusCodeFinder : IHttpExceptionStatusCodeFinder, ITransientDependency
{
    protected AbpExceptionHttpStatusCodeOptions Options { get; }

    public DefaultHttpExceptionStatusCodeFinder(IOptions<AbpExceptionHttpStatusCodeOptions> options)
    {
        Options = options.Value;
    }

    public virtual HttpStatusCode GetStatusCode(IOwinContext? context, Exception exception)
    {
        if (exception is IHasHttpStatusCode exceptionWithHttpStatusCode &&
            exceptionWithHttpStatusCode.HttpStatusCode > 0)
        {
            return (HttpStatusCode)exceptionWithHttpStatusCode.HttpStatusCode;
        }

        if (exception is IHasErrorCode exceptionWithErrorCode &&
            !string.IsNullOrWhiteSpace(exceptionWithErrorCode.Code) &&
            Options.ErrorCodeToHttpStatusCodeMappings.TryGetValue(exceptionWithErrorCode.Code!, out var mappedStatusCode))
        {
            return mappedStatusCode;
        }

        if (exception is System.Web.HttpException httpException)
        {
            var httpCode = httpException.GetHttpCode();
            if (httpCode >= 100 && httpCode <= 599)
            {
                return (HttpStatusCode)httpCode;
            }
        }

        if (exception is AbpAuthorizationException)
        {
            var isAuthenticated = context?.Request?.User?.Identity?.IsAuthenticated ?? false;
            return isAuthenticated ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
        }

        if (exception is AbpValidationException)
        {
            return HttpStatusCode.BadRequest;
        }

        if (exception is EntityNotFoundException)
        {
            return HttpStatusCode.NotFound;
        }

        if (exception is AbpDbConcurrencyException)
        {
            return HttpStatusCode.Conflict;
        }

        if (exception is NotImplementedException)
        {
            return HttpStatusCode.NotImplemented;
        }

        if (exception is IBusinessException)
        {
            return HttpStatusCode.Forbidden;
        }

        return HttpStatusCode.InternalServerError;
    }
}
