using System;
using System.Collections.Generic;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// Options for in-memory OWIN request rate limiting.
/// </summary>
public class AbpRateLimitingOptions
{
    /// <summary>
    /// Rate limiting is opt-in. Enable it in the host module configuration.
    /// </summary>
    public bool IsEnabled { get; set; } = false;

    public int PermitLimit { get; set; } = 300;

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    public bool TrustForwardedForHeader { get; set; } = false;

    public List<AbpRateLimitingRule> Rules { get; } = new List<AbpRateLimitingRule>();

    public List<string> IgnoredPaths { get; } = new List<string>();
}

public class AbpRateLimitingRule
{
    public string Name { get; set; } = string.Empty;

    public string PathPrefix { get; set; } = string.Empty;

    public int PermitLimit { get; set; } = 60;

    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Apply this rule only to unsafe HTTP methods (POST/PUT/PATCH/DELETE).
    /// </summary>
    public bool OnlyUnsafeMethods { get; set; }

    public AbpRateLimitingRule()
    {
    }

    public AbpRateLimitingRule(string name, string pathPrefix, int permitLimit, TimeSpan window)
    {
        Name = name;
        PathPrefix = pathPrefix;
        PermitLimit = permitLimit;
        Window = window;
    }
}
