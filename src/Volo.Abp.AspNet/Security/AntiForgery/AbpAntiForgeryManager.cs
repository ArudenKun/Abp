using System;
using System.IO;
using System.Security.Principal;
using System.Web;
using Microsoft.Extensions.Options;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Security.AntiForgery;

/// <summary>
/// Generates anti-forgery token cookies, including the modern ABP JavaScript-readable
/// <c>XSRF-TOKEN</c> cookie used by <c>abp.security.antiForgery.getToken()</c>.
/// </summary>
public interface IAbpAntiForgeryManager
{
    /// <summary>
    /// Generates and sets the anti-forgery validation cookie and token cookie on the response.
    /// </summary>
    void SetCookie(HttpContextBase httpContext);

    /// <summary>
    /// Generates and sets the anti-forgery validation cookie and token cookie on the response.
    /// </summary>
    void SetCookie(HttpResponseBase response, HttpRequestBase request);

    /// <summary>
    /// Generates and sets the anti-forgery validation cookie and token cookie on an OWIN response.
    /// </summary>
    void SetCookie(IOwinContext context);
}

public class AbpAntiForgeryManager : IAbpAntiForgeryManager
{
    protected IOptions<AbpAntiForgeryOptions> Options { get; }

    public AbpAntiForgeryManager(IOptions<AbpAntiForgeryOptions> options)
    {
        Options = Check.NotNull(options, nameof(options));
    }

    public virtual void SetCookie(HttpContextBase httpContext)
    {
        Check.NotNull(httpContext, nameof(httpContext));

        SetCookie(httpContext.Response, httpContext.Request, httpContext.User);
    }

    public virtual void SetCookie(HttpResponseBase response, HttpRequestBase request)
    {
        SetCookie(response, request, HttpContext.Current?.User);
    }

    protected virtual void SetCookie(
        HttpResponseBase response,
        HttpRequestBase request,
        IPrincipal? user)
    {
        Check.NotNull(response, nameof(response));
        Check.NotNull(request, nameof(request));

        var options = Options.Value;
        if (!options.IsEnabled)
        {
            return;
        }

        var oldCookieToken = request.Cookies?[options.ValidationCookieName]?.Value;
        var tokens = GenerateTokens(oldCookieToken, user);
        if (string.IsNullOrWhiteSpace(tokens.FormToken))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(tokens.CookieToken))
        {
            var validationCookie = new HttpCookie(
                options.ValidationCookieName,
                tokens.CookieToken
            )
            {
                Path = "/",
                HttpOnly = true,
                Secure = request.IsSecureConnection
            };
            response.Cookies.Set(validationCookie);
        }

        response.Cookies.Set(
            CreateTokenCookie(options, tokens.FormToken!, request.IsSecureConnection)
        );
    }

    public virtual void SetCookie(IOwinContext context)
    {
        Check.NotNull(context, nameof(context));

        var options = Options.Value;
        if (!options.IsEnabled)
        {
            return;
        }

        var oldCookieToken = context.Request.Cookies[options.ValidationCookieName];
        var tokens = GenerateTokens(oldCookieToken, context.Request.User);
        if (string.IsNullOrWhiteSpace(tokens.FormToken))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(tokens.CookieToken))
        {
            context.Response.Cookies.Append(
                options.ValidationCookieName,
                tokens.CookieToken,
                new CookieOptions
                {
                    Path = "/",
                    HttpOnly = true,
                    Secure = context.Request.IsSecure
                }
            );
        }

        var cookieOptions = options.TokenCookie;
        var owinCookieOptions = new CookieOptions
        {
            Path = string.IsNullOrWhiteSpace(cookieOptions.Path) ? "/" : cookieOptions.Path,
            HttpOnly = cookieOptions.HttpOnly,
            Secure = cookieOptions.Secure || context.Request.IsSecure
        };
        if (!string.IsNullOrWhiteSpace(cookieOptions.Domain))
        {
            owinCookieOptions.Domain = cookieOptions.Domain;
        }
        if (cookieOptions.Expiration > TimeSpan.Zero)
        {
            owinCookieOptions.Expires = DateTime.UtcNow.Add(cookieOptions.Expiration);
        }

        context.Response.Cookies.Append(
            cookieOptions.Name,
            tokens.FormToken!,
            owinCookieOptions
        );
    }

    protected virtual (string? CookieToken, string? FormToken) GenerateTokens(
        string? oldCookieToken,
        IPrincipal? user = null)
    {
        if (HttpContext.Current != null)
        {
            return GenerateTokensCore(oldCookieToken);
        }

        var previousContext = HttpContext.Current;
        var request = new HttpRequest("", "http://localhost/", "");
        var response = new HttpResponse(new StringWriter());
        var context = new HttpContext(request, response);
        if (user != null)
        {
            context.User = user;
        }

        HttpContext.Current = context;
        try
        {
            return GenerateTokensCore(oldCookieToken);
        }
        finally
        {
            HttpContext.Current = previousContext;
        }
    }

    protected virtual (string? CookieToken, string? FormToken) GenerateTokensCore(
        string? oldCookieToken)
    {
        try
        {
            global::System.Web.Helpers.AntiForgery.GetTokens(
                string.IsNullOrWhiteSpace(oldCookieToken) ? null : oldCookieToken,
                out var cookieToken,
                out var formToken
            );
            return (
                string.IsNullOrWhiteSpace(cookieToken) ? null : cookieToken,
                formToken
            );
        }
        catch
        {
            global::System.Web.Helpers.AntiForgery.GetTokens(null, out var cookieToken, out var formToken);
            return (
                string.IsNullOrWhiteSpace(cookieToken) ? null : cookieToken,
                formToken
            );
        }
    }

    protected virtual HttpCookie CreateTokenCookie(
        AbpAntiForgeryOptions options,
        string formToken,
        bool isSecureConnection)
    {
        var tokenCookieOptions = options.TokenCookie;
        var cookie = new HttpCookie(tokenCookieOptions.Name, formToken)
        {
            Path = string.IsNullOrWhiteSpace(tokenCookieOptions.Path)
                ? "/"
                : tokenCookieOptions.Path,
            HttpOnly = tokenCookieOptions.HttpOnly,
            Secure = tokenCookieOptions.Secure || isSecureConnection
        };

        if (!string.IsNullOrWhiteSpace(tokenCookieOptions.Domain))
        {
            cookie.Domain = tokenCookieOptions.Domain;
        }

        if (tokenCookieOptions.Expiration > TimeSpan.Zero)
        {
            cookie.Expires = DateTime.UtcNow.Add(tokenCookieOptions.Expiration);
        }

        return cookie;
    }
}
