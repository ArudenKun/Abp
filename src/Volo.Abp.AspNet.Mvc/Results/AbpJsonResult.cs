using System;
using System.Web.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Volo.Abp.AspNet.Json;
using Volo.Abp.Json;

namespace Volo.Abp.AspNet.Mvc.Results;

/// <summary>
/// JSON result used by ABP MVC controllers. Uses ABP's <see cref="IJsonSerializer"/> when available
/// and falls back to Newtonsoft.Json for manually created results.
/// </summary>
public class AbpJsonResult : JsonResult
{
    /// <summary>
    /// Gets or sets a value indicating whether this JSON result is camel cased on serialization.
    /// Default: true.
    /// </summary>
    public bool CamelCase { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this JSON result is indented on serialization.
    /// Default: false.
    /// </summary>
    public bool Indented { get; set; }

    /// <summary>
    /// Optional ABP JSON serializer. When <c>null</c>, a default Newtonsoft.Json serializer is used.
    /// </summary>
    public IJsonSerializer? Serializer { get; set; }

    public AbpJsonResult()
    {
        JsonRequestBehavior = JsonRequestBehavior.DenyGet;
        CamelCase = true;
    }

    public AbpJsonResult(object? data)
        : this()
    {
        Data = data;
    }

    public override void ExecuteResult(ControllerContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        var ignoreJsonRequestBehaviorDenyGet = false;
        if (context.HttpContext.Items.Contains("IgnoreJsonRequestBehaviorDenyGet"))
        {
            ignoreJsonRequestBehaviorDenyGet = string.Equals(
                context.HttpContext.Items["IgnoreJsonRequestBehaviorDenyGet"]?.ToString(),
                "true",
                StringComparison.OrdinalIgnoreCase
            );
        }

        if (!ignoreJsonRequestBehaviorDenyGet &&
            JsonRequestBehavior == JsonRequestBehavior.DenyGet &&
            string.Equals(context.HttpContext.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "This request has been blocked because sensitive information could be disclosed to third party web sites when this is used in a GET request. To allow GET requests, set JsonRequestBehavior to AllowGet."
            );
        }

        var response = context.HttpContext.Response;

        response.ContentType = !string.IsNullOrEmpty(ContentType) ? ContentType : "application/json";
        if (ContentEncoding != null)
        {
            response.ContentEncoding = ContentEncoding;
        }

        if (Data != null)
        {
            response.Write(Serialize(Data));
        }
    }

    protected virtual string Serialize(object data)
    {
        if (Serializer != null)
        {
            return Serializer.Serialize(data, CamelCase, Indented);
        }

        var settings = new JsonSerializerSettings
        {
            Formatting = Indented ? Formatting.Indented : Formatting.None,
            ContractResolver = CamelCase
                ? new AbpJsonCamelCaseContractResolver()
                : new DefaultContractResolver()
        };

        return JsonConvert.SerializeObject(data, settings);
    }
}
