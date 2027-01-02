using System;
using Medallion.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace Volo.Abp.DistributedLocking.SystemSqlServer;

/// <summary>
/// Registers the optional System.Data.SqlClient SQL Server distributed lock provider for
/// <see cref="Volo.Abp.DistributedLocking"/>.
/// </summary>
[DependsOn(typeof(AbpDistributedLockingModule))]
public class AbpDistributedLockingSystemSqlServerModule : AbpModule
{
    public const string ConfigurationSectionName = "AbpDistributedLocking:SystemSqlServer";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<AbpDistributedLockingSystemSqlServerOptions>(options =>
        {
            var connectionString = configuration[$"{ConfigurationSectionName}:ConnectionString"];
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.ConnectionString = connectionString;
            }

            var connectionStringName = configuration[$"{ConfigurationSectionName}:ConnectionStringName"];
            if (!string.IsNullOrWhiteSpace(connectionStringName))
            {
                options.ConnectionStringName = connectionStringName!;
            }
        });

        context.Services.TryAddSingleton<IDistributedLockProvider>(serviceProvider =>
        {
            var options = serviceProvider
                .GetRequiredService<IOptions<AbpDistributedLockingSystemSqlServerOptions>>()
                .Value;
            var configuration = serviceProvider.GetService<IConfiguration>();

            var connectionString = options.ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString) && configuration != null)
            {
                connectionString = configuration.GetConnectionString(options.ConnectionStringName);
            }

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new AbpException(
                    "No SQL Server connection string is configured for distributed locking. " +
                    $"Configure '{ConfigurationSectionName}:ConnectionString' or " +
                    $"ConnectionStrings:{options.ConnectionStringName}."
                );
            }

            return new SystemSqlServerDistributedLockProvider(connectionString!);
        });
    }
}
