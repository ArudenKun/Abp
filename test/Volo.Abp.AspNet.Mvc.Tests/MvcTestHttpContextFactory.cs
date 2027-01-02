using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using Microsoft.Owin;
using Moq;

namespace Volo.Abp.AspNet.Mvc.Tests;

internal sealed class FakeResponseState
{
    public int StatusCode { get; set; } = 200;

    public string? StatusDescription { get; set; }

    public string? ContentType { get; set; }

    public Encoding? ContentEncoding { get; set; }

    public NameValueCollection Headers { get; } = new NameValueCollection();

    public HttpCookieCollection Cookies { get; } = new HttpCookieCollection();

    public StringBuilder Body { get; } = new StringBuilder();

    public MemoryStream OutputStream { get; } = new MemoryStream();

    public bool SuppressFormsAuthenticationRedirect { get; set; }

    public bool TrySkipIisCustomErrors { get; set; }

    public bool Ended { get; set; }

    public string? TransferRequestPath { get; set; }

    public int ClearErrorCount { get; set; }

    public string BodyText => Body.ToString();
}

internal static class MvcTestHttpContextFactory
{
    public static HttpContextBase Create(IOwinContext owinContext, out FakeResponseState responseState)
    {
        var state = new FakeResponseState();
        responseState = state;

        var queryString = owinContext.Request.QueryString.HasValue
            ? HttpUtility.ParseQueryString(owinContext.Request.QueryString.Value)
            : new NameValueCollection();

        var form = new NameValueCollection();
        var headers = new NameValueCollection();
        foreach (var header in owinContext.Request.Headers)
        {
            headers.Add(header.Key, string.Join(",", header.Value));
        }

        var requestPath = owinContext.Request.Path.HasValue
            ? owinContext.Request.Path.Value
            : "/";
        var pathBase = owinContext.Request.PathBase.HasValue
            ? owinContext.Request.PathBase.Value
            : string.Empty;

        var requestMock = new Mock<HttpRequestBase>();
        requestMock.SetupGet(r => r.HttpMethod).Returns(owinContext.Request.Method);
        requestMock.SetupGet(r => r.Url).Returns(owinContext.Request.Uri);
        requestMock.SetupGet(r => r.Headers).Returns(headers);
        requestMock.SetupGet(r => r.QueryString).Returns(queryString);
        requestMock.SetupGet(r => r.Form).Returns(form);
        var cookies = new HttpCookieCollection();
        foreach (var cookie in owinContext.Request.Cookies)
        {
            cookies.Add(new HttpCookie(cookie.Key, cookie.Value));
        }
        requestMock.SetupGet(r => r.Cookies).Returns(cookies);
        requestMock.SetupGet(r => r.InputStream).Returns(Stream.Null);
        requestMock.SetupGet(r => r.Path).Returns(requestPath);
        requestMock.SetupGet(r => r.AppRelativeCurrentExecutionFilePath)
            .Returns("~" + requestPath);
        requestMock.SetupGet(r => r.PathInfo).Returns(string.Empty);
        requestMock.SetupGet(r => r.ApplicationPath).Returns(pathBase);
        requestMock.SetupGet(r => r.RawUrl).Returns(
            pathBase + requestPath +
            (owinContext.Request.QueryString.HasValue ? "?" + owinContext.Request.QueryString.Value : string.Empty)
        );
        requestMock.SetupGet(r => r.IsSecureConnection).Returns(
            string.Equals(owinContext.Request.Scheme, "https", StringComparison.OrdinalIgnoreCase)
        );
        requestMock.SetupGet(r => r.ContentType).Returns(owinContext.Request.ContentType ?? string.Empty);
        requestMock.SetupGet(r => r.UserAgent).Returns(headers["User-Agent"] ?? string.Empty);
        requestMock.SetupGet(r => r.AcceptTypes).Returns(
            headers["Accept"]?.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .ToArray() ?? Array.Empty<string>()
        );

        var responseMock = new Mock<HttpResponseBase>();
        responseMock
            .Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
            .Returns((string value) => value);
        responseMock.SetupGet(r => r.StatusCode).Returns(() => state.StatusCode);
        responseMock.SetupSet(r => r.StatusCode = It.IsAny<int>()).Callback<int>(value => state.StatusCode = value);
        responseMock.SetupGet(r => r.StatusDescription).Returns(() => state.StatusDescription!);
        responseMock
            .SetupSet(r => r.StatusDescription = It.IsAny<string>())
            .Callback<string?>(value => state.StatusDescription = value);
        responseMock.SetupGet(r => r.ContentType).Returns(() => state.ContentType!);
        responseMock
            .SetupSet(r => r.ContentType = It.IsAny<string>())
            .Callback<string?>(value => state.ContentType = value);
        responseMock.SetupGet(r => r.ContentEncoding).Returns(() => state.ContentEncoding!);
        responseMock
            .SetupSet(r => r.ContentEncoding = It.IsAny<Encoding>())
            .Callback<Encoding?>(value => state.ContentEncoding = value);
        responseMock.SetupGet(r => r.Headers).Returns(state.Headers);
        responseMock.SetupGet(r => r.Cookies).Returns(state.Cookies);
        responseMock
            .Setup(r => r.SetCookie(It.IsAny<HttpCookie>()))
            .Callback<HttpCookie>(cookie => state.Cookies.Set(cookie));
        responseMock
            .Setup(r => r.AppendCookie(It.IsAny<HttpCookie>()))
            .Callback<HttpCookie>(cookie => state.Cookies.Add(cookie));
        responseMock
            .Setup(r => r.AddHeader(It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string>((name, value) => state.Headers[name] = value);
        responseMock
            .Setup(r => r.AppendHeader(It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string>((name, value) => state.Headers.Add(name, value));
        responseMock
            .Setup(r => r.Write(It.IsAny<string>()))
            .Callback<string>(value => state.Body.Append(value));
        responseMock
            .SetupGet(r => r.Output)
            .Returns(new StringWriter(state.Body));
        responseMock
            .SetupGet(r => r.OutputStream)
            .Returns(state.OutputStream);
        responseMock.Setup(r => r.Clear()).Callback(() =>
        {
            state.Body.Clear();
            state.OutputStream.SetLength(0);
            state.Headers.Clear();
            state.Cookies.Clear();
        });
        responseMock.Setup(r => r.End()).Callback(() => state.Ended = true);
        responseMock
            .SetupGet(r => r.SuppressFormsAuthenticationRedirect)
            .Returns(() => state.SuppressFormsAuthenticationRedirect);
        responseMock
            .SetupSet(r => r.SuppressFormsAuthenticationRedirect = It.IsAny<bool>())
            .Callback<bool>(value => state.SuppressFormsAuthenticationRedirect = value);
        responseMock
            .SetupGet(r => r.TrySkipIisCustomErrors)
            .Returns(() => state.TrySkipIisCustomErrors);
        responseMock
            .SetupSet(r => r.TrySkipIisCustomErrors = It.IsAny<bool>())
            .Callback<bool>(value => state.TrySkipIisCustomErrors = value);

        var serverMock = new Mock<HttpServerUtilityBase>();
        serverMock.Setup(s => s.ClearError()).Callback(() => state.ClearErrorCount++);
        serverMock
            .Setup(s => s.TransferRequest(It.IsAny<string>(), It.IsAny<bool>()))
            .Callback<string, bool>((path, preserveForm) => state.TransferRequestPath = path);

        var items = new Dictionary<string, object>();
        var user = owinContext.Request.User;

        var contextMock = new Mock<HttpContextBase>();
        contextMock.SetupGet(c => c.Items).Returns(items);
        contextMock.SetupGet(c => c.Request).Returns(requestMock.Object);
        contextMock.SetupGet(c => c.Response).Returns(responseMock.Object);
        contextMock.SetupGet(c => c.Server).Returns(serverMock.Object);
        contextMock.SetupGet(c => c.User).Returns(() => user);

        var context = contextMock.Object;
        context.Items[AbpAspNetConsts.OwinEnvironmentKey] = owinContext.Environment;
        return context;
    }
}
