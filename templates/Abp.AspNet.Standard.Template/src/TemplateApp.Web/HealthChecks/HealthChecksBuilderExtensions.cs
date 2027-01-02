using Microsoft.Extensions.DependencyInjection;

namespace TemplateApp.Web.HealthChecks;

public static class HealthChecksBuilderExtensions
{
    public static IServiceCollection AddTemplatePrefixHealthChecks(this IServiceCollection services)
    {
        services.AddTransient<TemplatePrefixDatabaseCheck>();
        return services;
    }
}
