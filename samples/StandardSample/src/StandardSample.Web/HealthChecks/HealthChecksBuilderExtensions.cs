using Microsoft.Extensions.DependencyInjection;

namespace StandardSample.Web.HealthChecks;

public static class HealthChecksBuilderExtensions
{
    public static IServiceCollection AddStandardSampleHealthChecks(this IServiceCollection services)
    {
        services.AddTransient<StandardSampleDatabaseCheck>();
        return services;
    }
}
