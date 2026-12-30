using System.Collections.Generic;
using System.Net;

namespace Volo.Abp.AspNet.ExceptionHandling;

/// <summary>
/// Maps ABP error codes (<see cref="Volo.Abp.ExceptionHandling.IHasErrorCode.Code"/>) to HTTP status codes.
/// Mirrors the modern ABP <c>AbpExceptionHttpStatusCodeOptions</c> without depending on ASP.NET Core.
/// </summary>
public class AbpExceptionHttpStatusCodeOptions
{
    public IDictionary<string, HttpStatusCode> ErrorCodeToHttpStatusCodeMappings { get; }

    public AbpExceptionHttpStatusCodeOptions()
    {
        ErrorCodeToHttpStatusCodeMappings = new Dictionary<string, HttpStatusCode>();
    }

    public void Map(string errorCode, HttpStatusCode httpStatusCode)
    {
        ErrorCodeToHttpStatusCodeMappings[errorCode] = httpStatusCode;
    }
}
