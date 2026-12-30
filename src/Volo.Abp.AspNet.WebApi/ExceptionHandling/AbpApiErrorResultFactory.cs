using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Models;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Json;

namespace Volo.Abp.AspNet.WebApi.ExceptionHandling;

/// <summary>
/// Builds modern (<see cref="RemoteServiceErrorResponse"/>) or legacy (<see cref="AjaxResponse"/>)
/// HTTP error responses for Web API 2.
/// </summary>
public class AbpApiErrorResultFactory
{
    private readonly IExceptionToErrorInfoConverter _errorInfoConverter;
    private readonly ILegacyErrorInfoConverter _legacyErrorInfoConverter;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly AbpAspNetOptions _aspNetOptions;
    private readonly AbpExceptionHandlingOptions _exceptionHandlingOptions;

    public AbpApiErrorResultFactory(
        IExceptionToErrorInfoConverter errorInfoConverter,
        ILegacyErrorInfoConverter legacyErrorInfoConverter,
        IJsonSerializer jsonSerializer,
        IOptions<AbpAspNetOptions> aspNetOptions,
        IOptions<AbpExceptionHandlingOptions> exceptionHandlingOptions)
    {
        _errorInfoConverter = errorInfoConverter;
        _legacyErrorInfoConverter = legacyErrorInfoConverter;
        _jsonSerializer = jsonSerializer;
        _aspNetOptions = aspNetOptions.Value;
        _exceptionHandlingOptions = exceptionHandlingOptions.Value;
    }

    public virtual RemoteServiceErrorInfo ConvertException(Exception exception)
    {
        return _errorInfoConverter.Convert(exception, options =>
        {
            options.SendExceptionsDetailsToClients = _exceptionHandlingOptions.SendExceptionsDetailsToClients;
            options.SendStackTraceToClients = _exceptionHandlingOptions.SendStackTraceToClients;
            options.SendExceptionDataToClientTypes = _exceptionHandlingOptions.SendExceptionDataToClientTypes.ToList();
        });
    }

    public virtual HttpResponseMessage CreateErrorResponse(
        HttpRequestMessage request,
        HttpStatusCode statusCode,
        Exception exception,
        bool isAuthorization = false)
    {
        var errorInfo = ConvertException(exception);
        return CreateErrorResponse(request, statusCode, errorInfo, isAuthorization);
    }

    public virtual HttpResponseMessage CreateErrorResponse(
        HttpRequestMessage request,
        HttpStatusCode statusCode,
        RemoteServiceErrorInfo errorInfo,
        bool isAuthorization = false)
    {
        object payload = _aspNetOptions.UseLegacyAjaxResponse
            ? new AjaxResponse(_legacyErrorInfoConverter.Convert(errorInfo), isAuthorization)
            : new RemoteServiceErrorResponse(errorInfo);

        var json = _jsonSerializer.Serialize(payload, camelCase: true);
        var response = request.CreateResponse(statusCode);
        response.Content = new StringContent(json, Encoding.UTF8, "application/json");
        response.Headers.TryAddWithoutValidation(AbpHttpConsts.AbpErrorFormat, "true");
        return response;
    }
}
