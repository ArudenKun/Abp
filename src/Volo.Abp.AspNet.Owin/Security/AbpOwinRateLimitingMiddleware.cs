using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// In-memory per-client fixed-window rate limiting for OWIN requests.
/// </summary>
public class AbpOwinRateLimitingMiddleware
{
    private sealed class Counter
    {
        public DateTimeOffset WindowStart { get; set; }
        public int Count { get; set; }
        public object SyncRoot { get; } = new object();
    }

    private readonly AbpRateLimitingOptions _options;
    private readonly ConcurrentDictionary<string, Counter> _counters = new ConcurrentDictionary<string, Counter>(StringComparer.Ordinal);

    public AbpOwinRateLimitingMiddleware(IOptions<AbpRateLimitingOptions> options)
    {
        _options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_options.IsEnabled)
        {
            await next();
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        if (_options.IgnoredPaths.Any(ignored =>
                !string.IsNullOrEmpty(ignored) &&
                path.StartsWith(ignored, StringComparison.OrdinalIgnoreCase)))
        {
            await next();
            return;
        }

        var rule = MatchRule(path, context.Request.Method);
        var permitLimit = rule?.PermitLimit ?? _options.PermitLimit;
        var window = rule?.Window ?? _options.Window;
        var ruleName = rule?.Name ?? "global";

        if (permitLimit <= 0 || window <= TimeSpan.Zero)
        {
            await next();
            return;
        }

        var clientKey = ResolveClientKey(context);
        var key = ruleName + "|" + clientKey;
        var now = DateTimeOffset.UtcNow;
        var counter = _counters.GetOrAdd(key, _ => new Counter { WindowStart = now });

        int remaining;
        DateTimeOffset resetAt;
        bool allowed;

        lock (counter.SyncRoot)
        {
            if (now - counter.WindowStart >= window)
            {
                counter.WindowStart = now;
                counter.Count = 0;
            }

            counter.Count++;
            remaining = Math.Max(0, permitLimit - counter.Count);
            resetAt = counter.WindowStart + window;
            allowed = counter.Count <= permitLimit;
        }

        context.Response.Headers.Set("X-RateLimit-Limit", permitLimit.ToString(CultureInfo.InvariantCulture));
        context.Response.Headers.Set("X-RateLimit-Remaining", remaining.ToString(CultureInfo.InvariantCulture));
        context.Response.Headers.Set(
            "X-RateLimit-Reset",
            Math.Max(0, (long)Math.Ceiling((resetAt - now).TotalSeconds)).ToString(CultureInfo.InvariantCulture)
        );

        if (!allowed)
        {
            var retryAfter = Math.Max(1, (int)Math.Ceiling((resetAt - now).TotalSeconds));
            context.Response.StatusCode = 429;
            context.Response.ReasonPhrase = "Too Many Requests";
            context.Response.Headers.Set("Retry-After", retryAfter.ToString(CultureInfo.InvariantCulture));

            if (ShouldReturnJson(context, path))
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsync(
                    "{\"error\":{\"code\":\"TooManyRequests\",\"message\":\"Too many requests. Please try again later.\"}}"
                );
            }
            else
            {
                context.Response.ContentType = "text/plain; charset=utf-8";
                await context.Response.WriteAsync("Too many requests. Please try again later.");
            }

            return;
        }

        await next();
    }

    protected virtual AbpRateLimitingRule? MatchRule(string path, string method)
    {
        var isSafeMethod =
            string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "OPTIONS", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "TRACE", StringComparison.OrdinalIgnoreCase);

        return _options.Rules
            .Where(rule =>
                !string.IsNullOrEmpty(rule.PathPrefix) &&
                path.StartsWith(rule.PathPrefix, StringComparison.OrdinalIgnoreCase) &&
                (!rule.OnlyUnsafeMethods || !isSafeMethod)
            )
            .OrderByDescending(rule => rule.PathPrefix.Length)
            .FirstOrDefault();
    }

    protected virtual string ResolveClientKey(IOwinContext context)
    {
        if (_options.TrustForwardedForHeader)
        {
            var forwardedFor = context.Request.Headers.Get("X-Forwarded-For");
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                return forwardedFor!.Split(',')[0].Trim();
            }
        }

        return context.Request.RemoteIpAddress ?? "unknown";
    }

    protected virtual bool ShouldReturnJson(IOwinContext context, string path)
    {
        if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var accept = context.Request.Headers.Get("Accept");
        return !string.IsNullOrEmpty(accept) &&
               accept!.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
