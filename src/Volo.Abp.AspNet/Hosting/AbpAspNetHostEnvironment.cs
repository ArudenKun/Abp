using System;
using System.Configuration;

namespace Volo.Abp.AspNet.Hosting;

/// <summary>
/// Resolves the hosting environment name for classic ASP.NET / OWIN and console hosts.
/// </summary>
public static class AbpAspNetHostEnvironment
{
    public const string EnvironmentAppSettingKey = "Environment";

    public const string Development = "Development";

    public const string Production = "Production";

    public static string GetEnvironmentName()
    {
        var environmentName =
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        if (string.IsNullOrWhiteSpace(environmentName))
        {
            try
            {
                environmentName = ConfigurationManager.AppSettings[EnvironmentAppSettingKey];
            }
            catch
            {
                // ConfigurationManager may be unavailable in some test hosts.
            }
        }

        return string.IsNullOrWhiteSpace(environmentName)
            ? Production
            : environmentName!.Trim();
    }

    public static bool IsDevelopment()
    {
        return string.Equals(GetEnvironmentName(), Development, StringComparison.OrdinalIgnoreCase);
    }
}
