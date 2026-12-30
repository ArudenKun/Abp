using System;
using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.WebClientInfo;

/// <summary>
/// OWIN implementation of the modern ABP <see cref="IWebClientInfoProvider"/>.
/// <list type="bullet">
/// <item><description><see cref="BrowserInfo"/> returns the raw <c>User-Agent</c> header, like modern ASP.NET Core ABP.</description></item>
/// <item><description><see cref="DeviceInfo"/> is a lightweight "OS Browser" summary parsed from the user agent.</description></item>
/// <item><description><see cref="ClientIpAddress"/> uses the OWIN remote IP address by default, with optional <c>X-Forwarded-For</c> support.</description></item>
/// </list>
/// </summary>
public class OwinWebClientInfoProvider : IWebClientInfoProvider, ITransientDependency
{
    private static readonly Regex WindowsRegex = new(
        "Windows NT",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex AndroidRegex = new(
        "Android",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex IosRegex = new(
        "iPhone|iPad|iPod",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex MacOsRegex = new(
        "Mac OS X",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex LinuxRegex = new(
        "Linux",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex EdgeRegex = new(
        "Edg(?:e|A|iOS)?/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex OperaRegex = new(
        "OPR/|Opera/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex ChromeRegex = new(
        "Chrome/|CriOS/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex FirefoxRegex = new(
        "Firefox/|FxiOS/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex SafariRegex = new(
        "Safari/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );
    private static readonly Regex InternetExplorerRegex = new(
        "MSIE |Trident/",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    protected IOwinContextAccessor OwinContextAccessor { get; }
    protected AbpAspNetClientInfoOptions Options { get; }
    protected ILogger<OwinWebClientInfoProvider> Logger { get; }

    public OwinWebClientInfoProvider(
        IOwinContextAccessor owinContextAccessor,
        IOptions<AbpAspNetClientInfoOptions> options,
        ILogger<OwinWebClientInfoProvider> logger
    )
    {
        OwinContextAccessor = owinContextAccessor;
        Options = options.Value;
        Logger = logger;
    }

    public virtual string? BrowserInfo => GetRequest()?.Headers["User-Agent"];

    public virtual string? ClientIpAddress => GetClientIpAddress();

    public virtual string? DeviceInfo => ParseDeviceInfo(BrowserInfo);

    protected virtual IOwinRequest? GetRequest()
    {
        return OwinContextAccessor.Context?.Request;
    }

    protected virtual string? GetClientIpAddress()
    {
        try
        {
            var request = GetRequest();

            if (Options.UseXForwardedForHeader)
            {
                var forwarded = NormalizeIpAddress(
                    GetFirstForwardedAddress(request?.Headers["X-Forwarded-For"])
                );
                if (forwarded != null)
                {
                    return forwarded;
                }
            }

            var remoteIp = NormalizeIpAddress(request?.RemoteIpAddress);
            if (remoteIp != null)
            {
                return remoteIp;
            }

            if (Options.EnableSystemWebFallback)
            {
                var httpRequest = HttpContext.Current?.Request;
                if (httpRequest != null)
                {
                    if (Options.UseXForwardedForHeader)
                    {
                        var httpForwarded = NormalizeIpAddress(
                            GetFirstForwardedAddress(
                                httpRequest.ServerVariables["HTTP_X_FORWARDED_FOR"]
                            )
                        );
                        if (httpForwarded != null)
                        {
                            return httpForwarded;
                        }
                    }

                    return NormalizeIpAddress(httpRequest.UserHostAddress);
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Could not determine the client IP address.");
            return null;
        }
    }

    protected virtual string? GetFirstForwardedAddress(string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return null;
        }

        return headerValue!.Split(',')[0].Trim();
    }

    protected virtual string? NormalizeIpAddress(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value!.Trim();

        if (IPAddress.TryParse(value, out var address))
        {
            return address.ToString();
        }

        // [ipv6]:port
        if (value.StartsWith("[", StringComparison.Ordinal))
        {
            var closingBracketIndex = value.IndexOf(']');
            if (closingBracketIndex > 1)
            {
                var inner = value.Substring(1, closingBracketIndex - 1);
                if (IPAddress.TryParse(inner, out address))
                {
                    return address.ToString();
                }
            }

            return null;
        }

        // ipv4:port
        var firstColonIndex = value.IndexOf(':');
        if (firstColonIndex > 0 && value.LastIndexOf(':') == firstColonIndex)
        {
            if (IPAddress.TryParse(value.Substring(0, firstColonIndex), out address))
            {
                return address.ToString();
            }
        }

        return null;
    }

    protected virtual string? ParseDeviceInfo(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var operatingSystem = GetOperatingSystem(userAgent!);
        var browser = GetBrowser(userAgent!);

        if (operatingSystem == null && browser == null)
        {
            return null;
        }

        if (operatingSystem == null)
        {
            return browser;
        }

        if (browser == null)
        {
            return operatingSystem;
        }

        return operatingSystem + " " + browser;
    }

    protected virtual string? GetOperatingSystem(string userAgent)
    {
        if (WindowsRegex.IsMatch(userAgent))
        {
            return "Windows";
        }

        if (AndroidRegex.IsMatch(userAgent))
        {
            return "Android";
        }

        if (IosRegex.IsMatch(userAgent))
        {
            return "iOS";
        }

        if (MacOsRegex.IsMatch(userAgent))
        {
            return "macOS";
        }

        if (LinuxRegex.IsMatch(userAgent))
        {
            return "Linux";
        }

        return null;
    }

    protected virtual string? GetBrowser(string userAgent)
    {
        // Order matters: Edge and Opera user agents also contain Chrome and Safari tokens.
        if (InternetExplorerRegex.IsMatch(userAgent))
        {
            return "Internet Explorer";
        }

        if (EdgeRegex.IsMatch(userAgent))
        {
            return "Edge";
        }

        if (OperaRegex.IsMatch(userAgent))
        {
            return "Opera";
        }

        if (FirefoxRegex.IsMatch(userAgent))
        {
            return "Firefox";
        }

        if (ChromeRegex.IsMatch(userAgent))
        {
            return "Chrome";
        }

        if (SafariRegex.IsMatch(userAgent))
        {
            return "Safari";
        }

        return null;
    }
}
