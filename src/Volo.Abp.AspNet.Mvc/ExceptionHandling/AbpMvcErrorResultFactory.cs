using System;
using System.Linq;
using Microsoft.Extensions.Options;
using System.Web.Mvc;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Models;
using Volo.Abp.AspNet.Mvc.Results;
using Volo.Abp.Http;
using Volo.Abp.Json;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Converts exceptions to JSON error results using modern ABP error information and, when
/// <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/> is enabled, the legacy response envelope.
/// </summary>
public class AbpMvcErrorResultFactory
{
    protected IExceptionToErrorInfoConverter ExceptionToErrorInfoConverter { get; }
    protected ILegacyErrorInfoConverter LegacyErrorInfoConverter { get; }
    protected AbpExceptionHandlingOptions ExceptionHandlingOptions { get; }
    protected AbpAspNetOptions AspNetOptions { get; }
    protected IJsonSerializer JsonSerializer { get; }

    public AbpMvcErrorResultFactory(
        IExceptionToErrorInfoConverter exceptionToErrorInfoConverter,
        ILegacyErrorInfoConverter legacyErrorInfoConverter,
        IOptions<AbpExceptionHandlingOptions> exceptionHandlingOptions,
        IOptions<AbpAspNetOptions> aspNetOptions,
        IJsonSerializer jsonSerializer)
    {
        ExceptionToErrorInfoConverter = exceptionToErrorInfoConverter;
        LegacyErrorInfoConverter = legacyErrorInfoConverter;
        ExceptionHandlingOptions = exceptionHandlingOptions.Value;
        AspNetOptions = aspNetOptions.Value;
        JsonSerializer = jsonSerializer;
    }

    public virtual RemoteServiceErrorInfo ConvertException(Exception exception)
    {
        Check.NotNull(exception, nameof(exception));

        return ExceptionToErrorInfoConverter.Convert(exception, options =>
        {
            options.SendExceptionsDetailsToClients = ExceptionHandlingOptions.SendExceptionsDetailsToClients;
            options.SendStackTraceToClients = ExceptionHandlingOptions.SendStackTraceToClients;
            options.SendExceptionDataToClientTypes = ExceptionHandlingOptions.SendExceptionDataToClientTypes.ToList();
        });
    }

    public virtual JsonResult CreateJsonErrorResult(Exception exception, bool isAuthorization)
    {
        var errorInfo = ConvertException(exception);
        return CreateJsonErrorResult(errorInfo, isAuthorization);
    }

    public virtual JsonResult CreateJsonErrorResult(RemoteServiceErrorInfo errorInfo, bool isAuthorization)
    {
        Check.NotNull(errorInfo, nameof(errorInfo));

        object data;
        if (AspNetOptions.UseLegacyAjaxResponse)
        {
            data = new AjaxResponse(LegacyErrorInfoConverter.Convert(errorInfo), isAuthorization);
        }
        else
        {
            data = new RemoteServiceErrorResponse(errorInfo);
        }

        return new AbpJsonResult
        {
            Data = data,
            JsonRequestBehavior = JsonRequestBehavior.AllowGet,
            CamelCase = true,
            Indented = false,
            Serializer = JsonSerializer
        };
    }
}
