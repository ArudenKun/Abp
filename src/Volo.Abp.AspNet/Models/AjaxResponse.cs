using System;

namespace Volo.Abp.AspNet.Models;

/// <summary>
/// Legacy ABP AJAX response envelope without a typed result.
/// </summary>
[Serializable]
public class AjaxResponse : AjaxResponse<object>
{
    public AjaxResponse()
    {
    }

    public AjaxResponse(bool success)
        : base(success)
    {
    }

    public AjaxResponse(object? result)
        : base(result)
    {
    }

    public AjaxResponse(ErrorInfo error, bool unAuthorizedRequest = false)
        : base(error, unAuthorizedRequest)
    {
    }
}
